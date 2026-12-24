"""Roundtable remade (GM3 step 13's armour remake; Q287, Q288, Q324): the crusader.

Plain plate (no wings at knee and elbow, no tassets, no domed cops on the shoulders), a round disc on each shoulder, the
great helm (Q66) with two small wings (Q288); and to the shins, hanging straight and narrow: below rare a mail skirt split
front and back (Q324), from rare Roundtable's blue tabard (Q67), split front and back, its front and back panels open at
the sides. The ladder as the old one's where it still applies (Q64-Q68): a ridged helm and edged hems from uncommon; the
lily, gold trim and the blue from rare; a crowned collar and helm from epic; the table's twelve stones at legendary.

Built on rt13's pieces. rt13 itself is not changed: ct13, hm13 and hmroyal13 import it (and the step 18 clothing
build imports those)."""

import math

from mathutils import Matrix, Vector

import body
import fitkit as G
import forge as F
import itemkit as K
import rt13
from arm13 import P, gauntlets, mail, sabatons
from fitkit import L, arm, arm_at, both, chest, leg, plate, trunk
from itemkit import IM, MOVE, ROT, smoothstep

MAKER = "roundtable"
materials = rt13.materials

FALL = 0.905          # where the long cloth and mail leave the body (the hips' ring they hang from)
HEM = 0.330           # to the shins
SPLIT = 0.780         # the splits' top, front and back
SPLIT_DEG = 6.0       # half the split's opening at the hem, in degrees of the hips' ring
FLARE = 0.030         # straight and narrow: hardly any flare
CLEAR = 0.024         # clear of the legs at rest
DISC = dict(share=0.135, radius=0.064, out=0.026, down=-0.010, tilt=72.0, turn=-28.0)
WING = dict(height=0.78, inset=0.92, back=0.016, splay=30.0, feathers=((0.096, 80.0, 50.0), (0.082, 57.0, 30.0), (0.066, 34.0, 10.0)))
MAIL_FLARE = 0.08     # the mail skirt eased over the knees as the clothing's skirts are (straight from the thighs' widest, then out)
SEAT = 0.032           # the full plate's lowest lame over the seat off the trunk, with its trim (0.0215 + 0.0036 + 0.0022) and air
MAIL_G = 0.0110        # the chainmail's long mail skirt off the body (the full plate's stands further out, over the cuisses)
MAIL_OVER = 0.0060     # how far out of that mail the tabard over it hangs (the rings' depth and a little air)
MAIL_SPLIT = 0.640    # the mail skirt's splits start lower: above it the cuisses leave the inner thighs to the lining


def split_deg(z, top=SPLIT):
    """How far a split stands open at a height: shut above its top, opening from there as a pointed arch (at once, so
    no slit hangs under its tip) and easing to SPLIT_DEG 0.10 below it."""
    s = min(max((top - z) / 0.10, 0.0), 1.0)
    return SPLIT_DEG * (1.0 - (1.0 - s) ** 2)


def mail_surface(clear=CLEAR):
    """The long mail skirt's surface: at(z, degrees, extra) -> (built point, built centre)."""
    import cloth13
    return cloth13.skirt_surface(FALL, HEM, MAIL_FLARE, legs=clear)


def long_mail_skirt(m, tier, g=0.0150, start=FALL, clear=CLEAR, name="rtc.long-skirt-mail"):
    """The mail skirt to the shins (Q324, below rare; under the tabard on the chainmail): a half beside each leg, joined
    in front and behind down to the splits' top, split from there to the hem. On the clothing's skirt surface (falling
    straight from where the thighs hold it widest, eased toward the hem), so a bent knee has room under it."""
    skirt = IM(name)
    cy = body.TORSO(FALL)[3]
    surf = mail_surface(clear)

    def half(t, e):
        z = start + (HEM - start) * t
        n = 34
        a0 = split_deg(z, MAIL_SPLIT)
        return [surf(z, a0 + (180.0 - 2 * a0) * j / (n - 1), g + e)[0] for j in range(n)], L((0, cy, z))
    rows = max(int(round((start - HEM) / 0.021)), 4)
    mail(skirt, half, 0.0, 1.0, rows, m["steel"], scallops=18, closed=False)
    out = [P(both(skirt), "robe", 40.0)]
    if tier >= 1:
        # the hem edged (as the chainmail's sleeves and hose are from uncommon)
        edge = IM(name + "-hem")
        plate(edge, lambda t, e: half(1.0 - 0.025 * (1.0 - t), e + 0.0018), 3, m["trim"], None, (), thick=0.0024, closed=False)
        out.append(P(both(edge), "robe"))
    return out


def taut_chest(rows, top=1.30):
    """The tabard's rows (built points, top down) taut from the chest to the belt: down each column the cloth lies on
    the upper hull of its distance from the trunk's axis, so it falls straight from the bust (or the chest) instead
    of tucking in under it, where a coat's splints would show through."""
    lo, hi = L((0, 0, rt13.BELT[1] + 0.006)).z, L((0, 0, top)).z
    cy = body.TORSO(1.15)[3]
    out = [list(r) for r in rows]
    for j in range(len(rows[0])):
        idx = [i for i, r in enumerate(rows) if lo <= r[j].z <= hi]
        if len(idx) < 3:
            continue
        pts = [(rows[i][j].z, Vector((rows[i][j].x, rows[i][j].y - cy)).length) for i in idx]
        pts.sort()
        hull = []                                         # the upper hull of r over z
        for q in pts:
            while len(hull) >= 2 and (hull[-1][1] - hull[-2][1]) * (q[0] - hull[-2][0]) <= (q[1] - hull[-2][1]) * (hull[-1][0] - hull[-2][0]):
                hull.pop()
            hull.append(q)
        for i in idx:
            p = rows[i][j]
            r = Vector((p.x, p.y - cy)).length
            for (z0, r0), (z1, r1) in zip(hull, hull[1:]):
                if z0 <= p.z <= z1:
                    want = r0 + (r1 - r0) * (p.z - z0) / max(z1 - z0, 1e-9)
                    if want > r > 1e-6:
                        k = want / r
                        out[i][j] = Vector((p.x * k, cy + (p.y - cy) * k, p.z))
                    break
    return out


def on_cloth(im, start, lay, rows, clear):
    """Bends a badge merged at `lay` (vertices from `start`) onto the cloth's rows (built, top down, across): each
    vertex keeps its height over the badge's plane, the plane laid `clear` out of the cloth under it."""
    inv = lay.inverted()

    def cloth_y(x, z):
        hits = []
        for r in rows:
            for a, b in zip(r, r[1:]):
                if (a.x - x) * (b.x - x) <= 0 and abs(b.x - a.x) > 1e-9:
                    q = a.lerp(b, (x - a.x) / (b.x - a.x))
                    hits.append((q.z, q.y))
                    break
        hits.sort()
        for (z0, y0), (z1, y1) in zip(hits, hits[1:]):
            if z0 <= z <= z1:
                return y0 + (y1 - y0) * (z - z0) / max(z1 - z0, 1e-9)
        return None
    for i in range(start, len(im.v)):
        v = im.v[i]
        local = inv @ v
        base = lay @ Vector((local.x, 0.0, local.z))
        y = cloth_y(base.x, base.z)
        if y is not None:
            im.v[i] = Vector((v.x, v.y + (y - clear) - base.y, v.z))


def ring_point(z, degrees, g, keel=0.0):
    """The trunk's ring at a height grown by g, at any angle: between its points (snapped to them, the tabard's split
    edges went in 2.25-degree steps)."""
    f = (degrees % 360.0) / 360.0 * G.COUNT
    k0 = int(math.floor(f)) % G.COUNT
    return G.trunk_point(z, k0, g, hull=True, keel=keel).lerp(G.trunk_point(z, (k0 + 1) % G.COUNT, g, hull=True, keel=keel), f - math.floor(f))


def outside(p, q, cy):
    """p pushed out along its own direction from the trunk's axis (at cy) until it lies no nearer than q."""
    c = Vector((0.0, cy, p.z))
    rp, rq = (p - c).xy.length, (Vector((q.x, q.y, p.z)) - c).xy.length
    if rq > rp > 1e-6:
        d = (p - c) * (rq / rp)
        return Vector((d.x, cy + d.y, p.z))
    return p


def long_tabard(m, tier, over=None, seat=0.0):
    """Roundtable's blue tabard (Q67, from rare) to the shins (Q287): front and back panels from under the gorget's bib,
    open at the sides, belted, falling straight and narrow from the hips; each panel split up its middle from the hem
    to the splits' top; a gold border round every edge, the lily on the chest, the table's ring round it at legendary.
    `over` (the mail skirt's surface and how far out of it) keeps the panels outside a long mail skirt worn under them;
    `seat` (how far the plates over the seat stand off the trunk) outside the fauld's lames there.
    """
    cloth, gold = "rt.tabard", m["gold"]
    im = IM("rtc.tabard")
    rows_n, cols = 64, 33
    mid = cols // 2
    out = []
    zl = 1.170                                       # the lily's height on the chest
    front_rows = []                                  # the front panel's whole rows as built (the badge lies on them)

    def tighten(rows, centre):
        tight = taut_chest(rows)
        if centre == 0.0:
            front_rows.extend(tight)
        return tight
    for centre, spread_top, spread_hem in ((0.0, 44.0, 46.0), (180.0, 50.0, 51.0)):
        def top_of(u, centre=centre, spread_top=spread_top):
            degrees0 = centre - spread_top + 2 * spread_top * u
            return 1.322 - 0.052 * G.front(degrees0, 2.2) - 0.012 * G.front(degrees0 + 180, 2) - 0.008

        # the split's tip on the last whole row, so its first split row already stands open
        step = (HEM - top_of(0.5)) / (rows_n - 1)
        tip = next(top_of(0.5) + step * i for i in range(rows_n) if top_of(0.5) + step * i < SPLIT) - step

        def point(u, t, half=0, centre=centre, spread_top=spread_top, spread_hem=spread_hem, top_of=top_of, tip=tip):
            """The panel's point at u across (0 to 1) and t down; half -1 or 1 a side of the split (u to or from 0.5)."""
            top = top_of(u)
            z = top + (HEM - top) * t
            below = smoothstep(FALL, HEM, z)
            spread = spread_top + (spread_hem - spread_top) * below
            if half == 0:
                degrees = centre - spread + 2 * spread * u
            else:
                gap = split_deg(z, tip)
                degrees = centre + half * gap + (spread - gap) * (2 * u - 1)
            zr = max(z, FALL)
            g = rt13.tabard_g(degrees, zr)
            fold = 0.0070 * below ** 0.8 * math.cos(2 * math.pi * 2.5 * u) ** 2       # a few heavy folds
            keel = 0.0065 * G.front(degrees, 4) * smoothstep(0.98, 1.10, zr)
            p = ring_point(zr, degrees, g + fold, keel)
            if z < zr:
                cy = body.TORSO(zr)[3]
                f = FLARE * below
                p = Vector((p.x * (1 + f * 0.6), cy + (p.y - cy) * (1 + f * 0.5), z))
                p = G.clear_legs(p, 0.032)
                if seat:
                    # outside the plates over the seat (the fauld's lowest lame, whose trim showed through behind)
                    p = outside(p, ring_point(z, degrees, seat * smoothstep(0.835, 0.865, z)), cy)
                if over:
                    # outside the mail skirt under it
                    p = outside(p, over[0](z, degrees, over[1])[0], cy)
            return L(p)
        full, lefts, rights = [], [], []
        whole = []
        for i in range(rows_n):
            t = i / (rows_n - 1)
            zc = top_of(0.5) + (HEM - top_of(0.5)) * t
            if zc >= SPLIT:
                whole.append([point(j / (cols - 1), t) for j in range(cols)])
            else:
                if whole:
                    full += [im.add(r) for r in tighten(whole, centre)]
                    whole = []
                lefts.append(im.add([point(j / (cols - 1), t, -1) for j in range(mid + 1)]))
                rights.append(im.add([point(j / (cols - 1), t, 1) for j in range(mid, cols)]))
        for a, b in zip(full, full[1:]):
            im.bridge(a, b, cloth, closed=False)
        if lefts:
            im.bridge(full[-1][:mid + 1], lefts[0], cloth, closed=False)
            im.bridge(full[-1][mid:], rights[0], cloth, closed=False)
            for a, b in zip(lefts, lefts[1:]):
                im.bridge(a, b, cloth, closed=False)
            for a, b in zip(rights, rights[1:]):
                im.bridge(a, b, cloth, closed=False)
        if whole:
            full += [im.add(r) for r in tighten(whole, centre)]
        v = im.v
        # gold round every edge: the sides, the top, the hem and the split's two edges
        K.tube(im, [v[r[0]] for r in full] + [v[r[0]] for r in lefts], 0.0026, seg=6, mat=gold, caps=False)
        K.tube(im, [v[r[-1]] for r in full] + [v[r[-1]] for r in rights], 0.0026, seg=6, mat=gold, caps=False)
        K.tube(im, [v[i] for i in full[0]], 0.0024, seg=6, mat=gold, caps=False)
        if lefts:
            K.tube(im, [v[i] for i in lefts[-1]], 0.0026, seg=6, mat=gold, caps=False)
            K.tube(im, [v[i] for i in rights[-1]], 0.0026, seg=6, mat=gold, caps=False)
            tip = v[full[-1][mid]]
            K.tube(im, [tip] + [v[r[-1]] for r in lefts], 0.0026, seg=6, mat=gold, caps=False)
            K.tube(im, [tip] + [v[r[0]] for r in rights], 0.0026, seg=6, mat=gold, caps=False)
        else:
            K.tube(im, [v[i] for i in full[-1]], 0.0026, seg=6, mat=gold, caps=False)
    out.append(P(im, "robe", 40.0))
    belt = IM("rtc.belt")

    def band(t, e):
        z = rt13.BELT[0] + (rt13.BELT[1] - rt13.BELT[0]) * t
        return trunk(z, lambda degrees: rt13.tabard_g(degrees, z) + 0.0045 + e, hull=True)
    plate(belt, band, 4, "rt.belt", None, (), thick=0.0030)
    buckle = IM("buckle")
    F.plate_xz(buckle, K.rounded([(-0.019, -0.017), (0.019, -0.017), (0.019, 0.017), (-0.019, 0.017)], 0.005), 0.0042, 0.0012, gold)
    F.plate_xz(buckle, K.rounded([(-0.011, -0.009), (0.011, -0.009), (0.011, 0.009), (-0.011, 0.009)], 0.003), 0.0046, 0.0010, "rt.belt")
    zb = (rt13.BELT[0] + rt13.BELT[1]) / 2
    belt.merge(buckle, chest(zb, rt13.tabard_g(0.0, zb) + 0.0075, out=0.0))
    out.append(P(belt, "trunk"))
    badge = IM("rtc.tabard-badge")
    lay = chest(zl, rt13.tabard_g(0.0, zl) + 0.0010, 0.0, out=0.0025)
    start = len(badge.v)
    badge.merge(rt13.lily_badge(m, 0.085), lay)
    on_cloth(badge, start, lay, front_rows, 0.0035)
    if tier >= 4:
        ring = IM("table")
        K.torus(ring, 0.056, 0.0032, gold, seg=56, around=8, matrix=ROT("X", 90))
        for i in range(12):
            a = 2 * math.pi * i / 12
            K.gem(ring, (0.056 * math.sin(a), -0.0015, 0.056 * math.cos(a)), 0.0056, facets=6, mat=m["gem"], axis_matrix=ROT("X", 90), back=False)
        lay = chest(zl - 0.004, rt13.tabard_g(0.0, zl) + 0.0010, 0.0, out=0.0040)
        start = len(badge.v)
        badge.merge(ring, lay)
        on_cloth(badge, start, lay, front_rows, 0.0050)
    out.append(P(badge, "trunk", 30.0))
    return out


def discs(m, tier):
    """A round disc on each shoulder (Q287): flat, a little domed, standing on the outside of the shoulder's lames;
    a rim of trim from uncommon (gold from rare), the lily on it from rare, a stone in its boss at legendary."""
    steel, trim, gold = m["steel"], m["trim"], m["gold"]
    im = IM("rtc.disc")
    p, tangent, n, b = arm_at(DISC["share"])
    big = (body.ARM_RADII(0.10)[0] / 0.046) ** 0.5
    r = DISC["radius"] * big
    turn = math.radians(DISC["turn"])
    reach = body.ARM_RADII(DISC["share"])[0] + DISC["out"]
    centre = L(p) + Vector((reach * math.cos(turn), reach * math.sin(turn), DISC["down"]))
    # facing out and a little forward and up, so it reads round from the front at three-quarters
    lay = MOVE(*centre) @ ROT("Z", DISC["turn"]) @ ROT("Y", DISC["tilt"])
    K.lathe(im, [(0.0, 0.0085), (r * 0.45, 0.0078), (r * 0.80, 0.0048), (r, 0.0), (r * 0.97, -0.0040), (0.0, -0.0040)], seg=48, mat=steel,
            axis_matrix=lay)
    rim = trim if tier == 1 else gold if tier >= 2 else steel
    K.torus(im, r * 0.985, 0.0036, rim, seg=48, around=8, matrix=lay)
    if tier < 2:
        K.lathe(im, [(0.0, 0.0175), (0.0095, 0.0150), (0.0145, 0.0080), (0.0150, 0.0060), (0.0, 0.0060)], seg=24, mat=steel, axis_matrix=lay)
    else:
        # the lily on the disc's face, upright (its front the disc's axis, its top up the disc)
        upright = Matrix(((0, 0, -1, 0), (1, 0, 0, 0), (0, -1, 0, 0), (0, 0, 0, 1)))
        im.merge(rt13.lily_badge(m, 0.046 * big), lay @ MOVE(0.0, 0.0, 0.0090) @ upright)
    if tier >= 4:
        for i in range(4):
            a = 2 * math.pi * (i + 0.5) / 4
            K.gem(im, lay @ Vector((r * 0.80 * math.cos(a), r * 0.80 * math.sin(a), 0.0058)), 0.0052, facets=6, mat=m["gem"],
                  axis_matrix=lay, back=False)
    return [P(both(im), "mix:shoulder.{s}=0.15,upper_arm.{s}=0.85")]


def wings(m, tier, box):
    """The helm's two small wings (Q288): three steel feathers each, rising back from above the temple; trim from
    uncommon, gold from rare."""
    mat = m["steel"] if tier == 0 else m["trim"] if tier == 1 else m["gold"]
    im = IM("rtc.wings")
    rx = box["hx"] + 0.010
    h = box["z1"] - box["z0"]
    z0, z1 = box["z0"] - 0.022, box["z1"] + 0.014          # the helm's own foot and top (as great_helm's)
    root = Vector((rx * WING["inset"], box["cy"] + WING["back"], z0 + (z1 - z0) * WING["height"]))
    for k, (length, up, turn) in enumerate(WING["feathers"]):
        w = 0.023 - 0.002 * k
        feather = IM("feather")
        F.plate_xz(feather, K.rounded([(-w * 0.50, 0.0), (w * 0.50, 0.0), (w * 0.42, length * 0.78), (0.0, length), (-w * 0.30, length * 0.80)], 0.004),
                   0.0030, 0.0010, mat)
        # in the side's plane (Y back, Z up), leaning back from the root
        # the outline into the side's plane (its X back, Z up), leaning back from upright, splayed out from the side and
        # turned to face forward, each feather a little less than the one above it (a fan: from any side some of them
        # face the eye; all edge on from one side, a wing reads as a spike)
        im.merge(feather, MOVE(*root) @ ROT("Z", -turn) @ ROT("Y", WING["splay"]) @ ROT("X", -(90.0 - up)) @ ROT("Z", 90) @ MOVE(0.0, 0.0, -0.006))
    return both(im)


def winged_helm(ctx, m, tier):
    """rt13's great helm (Q66) with the two small wings (Q288)."""
    helm = rt13.great_helm(ctx, m, tier)
    helm["im"].merge(wings(m, tier, rt13.head_box(ctx)))
    return helm


def channels(m):
    """The star metal's light (legendary): lines down the shins and forearms, as rt13's."""
    out = []
    for rule, values, bone in ((lambda v: leg(v, 0.0114, arc=(-90, -90), count=1), [0.430 - 0.0150 * i for i in range(20)], "bone:shin.{s}"),
                               (lambda v: arm(v, 0.0098, arc=(0, 0), count=1), [0.620 + 0.0130 * i for i in range(20)], "bone:forearm.{s}")):
        line = IM("rt.channel")
        K.tube(line, [rule(v)[0][0] for v in values], 0.0030, seg=8, mat=m["deep"], flat=0.6)
        out.append(P(both(line), bone, 30.0))
    return out


def full_plate(ctx, tier):
    m = materials(tier)
    out = rt13.plate_linings(ctx, m)
    plates = IM("rt.cuirass")
    rt13.cuirass(m, tier, plates)
    out.append(P(plates, "trunk"))
    neck = IM("rt.collar")
    rt13.collar(m, tier, neck)
    out.append(P(neck, "trunk"))
    out += [p for p in rt13.arms_and_legs(m, tier) if p["im"].name != "rt.tasset"]
    out += discs(m, tier)
    out.append(rt13.gauntlet_cuffs(m, tier))
    out += gauntlets(ctx, m["steel"])
    out += sabatons(ctx, m["steel"])
    out.append(winged_helm(ctx, m, tier))
    if tier >= 2:
        out += long_tabard(m, tier, seat=SEAT)
    else:
        out += long_mail_skirt(m, tier)
    if tier >= 4:
        out += channels(m)
    return out


CHAIN_DROP = {"rt.mail-skirt", "rt.mail-skirt-apron", "rt.mail-skirt-tail", "rt.knee-wing", "rt.elbow-wing", "rt.tabard", "rt.belt",
              "rt.tabard-badge"}


def chainmail(ctx, tier):
    """The old game's chain (Q66: the mail coif, no helmet) with the hauberk's skirt to the shins, split front and back
    (Q324), the shoulder discs, and the long tabard over it from rare."""
    m = materials(tier)
    out = [p for p in rt13.chainmail(ctx, tier) if "obj" in p or p["im"].name not in CHAIN_DROP]
    out += long_mail_skirt(m, tier, g=MAIL_G)
    out += discs(m, tier)
    if tier >= 2:
        out += long_tabard(m, tier, over=(mail_surface(), MAIL_G + MAIL_OVER))
    return out


SPLINT_DROP = {"rt.knee-wing", "rt.elbow-wing", "rt.pauldron", "rt.tabard", "rt.belt", "rt.tabard-badge", "rt.helm"}


def splint_mail(ctx, tier):
    """Steel splints over the quilted coat (its split skirt to mid-thigh), a mail skirt under it to the shins below rare
    (Q324), the shoulder discs, the winged great helm, the long tabard from rare."""
    m = materials(tier)
    out = [p for p in rt13.splint_mail(ctx, tier) if "obj" in p or p["im"].name not in SPLINT_DROP]
    out.append(winged_helm(ctx, m, tier))
    out += discs(m, tier)
    if tier >= 2:
        out += long_tabard(m, tier)
    else:
        out += long_mail_skirt(m, tier, g=0.0040, start=0.700, clear=0.018)
    return out


TYPES = {"full-plate": full_plate, "chainmail": chainmail, "splint-mail": splint_mail}


def outfit(kind, tier, ctx):
    """One type, or several joined by "+" (an armour with a shield)."""
    out = []
    for one in kind.split("+"):
        if one in TYPES:
            out += TYPES[one](ctx, tier)
        else:
            import sh13
            out += [{"im": im, "rule": "bone:forearm.L", "sharp": 34.0, "socket": "socket.shield.L"} for im in sh13.SHIELDS[one](tier, maker=MAKER)]
    return out
