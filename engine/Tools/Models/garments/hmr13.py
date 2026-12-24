# hmr13.py: the Hellmade heavy armour remade (GM3 step 13, the armour remake; the manager's scratch). The user's answer
# (2026-12-17) Q296 "Throne knight": big rounded shoulders of layered gold-edged lames rising toward the neck like a
# throne's back (Q299), a long cape trailing on the ground, a short skirt, the crown as approved.
# A new module: hm13.py and hmroyal13.py (imported by the step 18 build) stay as they are; their pieces are reused,
# the horned pauldrons, the calf-length cape and the long skirt replaced.
# (GM3 step 18: the manager's step 13 module as approved, its environment switches constants at their own values.)
import math

from mathutils import Vector

import body
import ct13
import fitkit as G
import itemkit as K
import hm13
import hmroyal13
from hm13 import MAKER, LADDER, materials, tongue, ramp, ruby_lozenge, gold_flame, flame_outline
from arm13 import P
from fitkit import L, both, plate, arm_at
from itemkit import IM, MOVE, ROT, smoothstep
import forge as F

SKIRT_HEM = 0.775        # the short skirt (Q296): just below the seat (the approved one fell to 0.600, above the knee)
MAIL_HEM = 0.725         # the mail skirt under the tassets below rare, as short
TASSETS = ((0.892, 0.846, 0.0270), (0.858, 0.812, 0.0300), (0.824, 0.770, 0.0330))   # and the tassets

# ------------------------------------------------------------------------------------------------ the throne shoulders

# the lames from the arm's side up over the shoulder to the neck, each over the one below it (its lower edge, gold
# from uncommon and cut as tongues of flame, the step that shows): the angle in the shoulder's upright plane (0 straight
# out, 90 straight up, toward 180 inward) from its lower edge to its upper, how far it stands out of the one under it,
# its spread from the front to the back (degrees round the shoulder, the front negative), and its rule
LAMES = (
    (-62.0, -14.0, 0.0000, (-60.0, 60.0), "arm"),
    (-26.0, 24.0, 0.0050, (-62.0, 62.0), "arm"),
    (12.0, 66.0, 0.0100, (-64.0, 66.0), "cop"),
    (54.0, 104.0, 0.0150, (-60.0, 70.0), "cop"),
)
RISE = 0.010             # how much further the lames stand out toward the neck
TONGUE_DROP = 9.0        # degrees the flame tongues hang below a lame's lower edge
# the flanges standing beside the neck, stepping up toward it (the throne's back, Q299): from the outer, lowest, to the
# inner, tallest: how far out of the coif, the height of its top above its foot at its middle, its plan's spread round
# the neck (0 straight out, the front negative)
FLANGES = (
    (0.090, 0.095, (-50.0, 70.0)),
    (0.070, 0.135, (-44.0, 78.0)),
    (0.050, 0.172, (-38.0, 86.0)),
)
UNDER_R = 0.086   # the mail under the shoulders (inside the lames' 0.098)
FLANGE_FOOT = 0.028      # the flanges' feet above the shoulder's centre (in the gorget, under the cop's inner edge)
FLANGE_LEAN = 0.016      # how much further out each flange's top stands than its foot
FLAME_LICK = 0.020       # the flame tongues along a flange's top


def _shoulder_centre():
    p, tangent, n, b = arm_at(0.09)
    return Vector((p.x + 0.004, p.y, p.z - 0.012))


def _big():
    return (body.ARM_RADII(0.10)[0] / 0.046) ** 0.5


def _neck_r():
    """The coif's radius round the neck (the neck's own, the mail over it)."""
    a, df, db, cy = body.TORSO(1.36)
    return max(a, 0.5 * (df + db)) + 0.014


def lame_ring(k, rise=RISE):
    """Lame k of the shoulder as a ring rule (t 0 at its lower edge, 1 at its upper; across from the front to the
    back): a band of a dome over the shoulder."""
    a0, a1, off, (s0, s1), _ = LAMES[k]
    c = _shoulder_centre()
    big = _big()
    n = 29

    def ring(t, e):
        points = []
        for j in range(n):
            u = j / (n - 1)
            psi = math.radians(s0 + (s1 - s0) * u)
            # the lower edge cut as tongues of flame (they hang from it); none at the ends, where it curls in
            edge = TONGUE_DROP * tongue(u, 5) * ramp(1.0 - t, 0.20) * math.sin(math.pi * u) ** 0.5
            phi = a0 + (a1 - a0) * t - edge
            r = (0.098 + off) * big + rise * big * smoothstep(50.0, 110.0, phi) + e
            d = 0.88 * r
            f = math.radians(phi)
            q = Vector((r * math.cos(f) * math.cos(psi), d * math.sin(psi), r * math.sin(f) * math.cos(psi)))
            points.append(L(c + q))
        return points, L(c)
    return ring


def flange_ring(i):
    """Flange i beside the neck as a ring rule (t 0 at its foot, 1 at its top; across from the front round the outside
    to the back): an upright plate on an arc round the neck, leaning out a little toward its top, tallest a little
    behind the shoulder's middle and lower toward its ends, its top cut as tongues of flame rising."""
    gap, tall, (s0, s1) = FLANGES[i]
    c = _shoulder_centre()
    big = _big()
    cy = body.TORSO(1.36)[3]
    rho0 = _neck_r() + gap * big
    foot = c.z + FLANGE_FOOT
    n = 41

    def ring(t, e):
        points = []
        for j in range(n):
            u = j / (n - 1)
            alpha = s0 + (s1 - s0) * u
            mid = 0.5 * (s0 + s1) + 6.0
            span = 0.5 * (s1 - s0) + 6.0
            shape = max(0.0, 1.0 - ((alpha - mid) / span) ** 2) ** 0.55
            height = tall * big * (0.30 + 0.70 * shape)
            lick = FLAME_LICK * big * tongue(u, 6) * ramp(t, 0.22) * math.sin(math.pi * u) ** 0.6
            z = foot + (height + lick) * t
            rho = rho0 + FLANGE_LEAN * big * t * t + e
            a = math.radians(alpha)
            points.append(L(Vector((rho * math.cos(a), cy + rho * math.sin(a), z))))
        return points, L(Vector((0.0, cy, foot + 0.5 * tall * big * t)))
    return ring


def throne_shoulders(m, tier):
    """Q296: big rounded shoulders of layered lames from the arm's side up over the shoulder, and beside the neck three
    flanges standing up, each taller and nearer the neck than the last, so the shoulders rise toward the neck like a
    throne's back (Q299); every lame's lower edge and every flange's top rimmed (gold from uncommon) and cut as tongues
    of flame (the maker's edge). From rare a ruby in its gold lozenge on the cop; from epic a gold flame standing on the
    tallest flange's crown; legendary their hearts alight."""
    steel, trim = m["steel"], m["trim"]
    out = []
    groups = {"arm": IM("hmr.shoulder-lames"), "cop": IM("hmr.shoulder-cop"), "back": IM("hmr.shoulder-flanges")}
    for k, (a0, a1, off, spread, rule) in enumerate(LAMES):
        im = groups[rule]
        ring = lame_ring(k)
        plate(im, ring, 16, steel, trim, ("start",), closed=False, wide=0.16)
        K.tube(im, ring(0.0, 0.0024)[0], 0.0026, seg=8, mat=trim)
    for i in range(len(FLANGES)):
        ring = flange_ring(i)
        plate(groups["back"], ring, 14, steel, trim, ("end",), closed=False, wide=0.14)
        K.tube(groups["back"], ring(1.0, 0.0020)[0], 0.0026, seg=8, mat=trim)
    if tier >= 2:
        cop = lame_ring(2)
        pts, c = cop(0.55, 0.0040)
        q = pts[len(pts) // 2 - 2]
        nrm = (q - c).normalized()
        groups["cop"].merge(ruby_lozenge(m, 0.024, 0.030, "hmr.cop-lozenge"),
                            MOVE(*q) @ nrm.to_track_quat("-Y", "Z").to_matrix().to_4x4())
    if tier >= 3:
        from mathutils import Matrix
        tall = 0.040 if tier >= 4 else 0.032
        top = flange_ring(len(FLANGES) - 1)
        crest = top(1.0, 0.0)[0]
        j = len(crest) // 2 + 3
        q = crest[j]
        up = Vector((0.0, 0.0, 1.0))
        way = (crest[j + 1] - crest[j - 1]).normalized()
        flame = gold_flame(m, tall, tall * 0.55, "hmr.crest-flame")
        if tier >= 4:
            F.plate_xz(flame, flame_outline(tall * 0.46, tall * 0.24), 0.0012, 0.0003, m["glow"], at=(0.0, tall * 0.12), y=-0.0026)
        out_dir = up.cross(way).normalized()
        frame = Matrix((way, out_dir, up)).transposed().to_4x4()
        groups["back"].merge(flame, MOVE(*(q - up * 0.010)) @ frame)
    MAIL_BACK = 124.0
    # mail under it all, a dome over the shoulder from the arm's side up to the neck: where the arm drawn forward opens
    # the lames from the flanges the mail shows, not the arming coat's (in the magenta check the body showed there)
    from arm13 import mail
    under = IM("hmr.shoulder-mail")
    c = _shoulder_centre()
    big = _big()

    def dome(t, e):
        phi = math.radians(-70.0 + 178.0 * t)
        points = []
        for j in range(33):
            psi = math.radians(-82.0 + (MAIL_BACK + 82.0) * j / 32)
            r = (UNDER_R + 0.012 * smoothstep(40.0, 108.0, math.degrees(phi))) * big + e
            q = Vector((r * math.cos(phi) * math.cos(psi), 0.88 * r * math.sin(psi), r * math.sin(phi) * math.cos(psi)))
            points.append(L(c + q))
        return points, L(c)
    mail(under, dome, 0.0, 1.0, 9, steel, scallops=8, closed=False)
    out.append(P(both(under), "mix:shoulder.{s}=0.40,upper_arm.{s}=0.60"))
    rules = {"arm": "arm", "cop": "mix:shoulder.{s}=0.40,upper_arm.{s}=0.60",
             "back": "mix:shoulder.{s}=0.70,chest=0.30"}
    for key, im in groups.items():
        out.append(P(both(im), rules[key]))
    return out


# ------------------------------------------------------------------------------------------------ the trailing cape

TRAIN = 0.140            # how far the cape's foot runs back along the ground behind
HEM_BACK, HEM_SIDE = 0.004, 0.070     # the hem's height at the back's middle and at the front edges


def hem_of(u):
    """The hem's height across the cape (u 0..1, its middle at 0.5): on the ground behind, rising toward its edges."""
    return HEM_BACK + (HEM_SIDE - HEM_BACK) * abs(2.0 * u - 1.0) ** 2.2


def cape(m, tier, rows=64, cols=81, clasp_z=1.286, clasp_deg=30.0, clasp_g=0.0235, over=None):
    """Q296: the royal cape (Q131) from the upper back to the ground and along it behind (its train): gathered at the
    top, falling in deepening folds, sweeping back, its foot running back over the ground; its hem rising toward its
    front edges. Black below rare, crimson from rare (Q125, Q132); gold borders from uncommon (a band along the top,
    down both sides and round the hem); gold flames rising from the hem band from rare, a ruby at each flame's foot
    from epic, their hearts alight at legendary. Rigged as a robe is (the thighs' and shins' below the hips): on the
    cape's rule its foot sank up to 16 cm into the ground in the clips' crouching stances; the engine's springs lay
    it on the ground."""
    out = []
    cloth = "hm.cape" if tier >= 2 else "hm.cape-black"
    gold = m["gold"]
    im = IM("hmr.cape")
    side_band, top_band, hem_band = 0.060, 0.028, 0.034
    top = hmroyal13.CAPE_TOP
    rule = "train"

    def half(z):
        return 58.0 + 12.0 * smoothstep(top, 1.10, z) + 12.0 * smoothstep(1.10, 0.10, z)

    def fold(u, z):
        below = smoothstep(top, 0.20, z)
        w = 0.5 + 0.5 * math.cos(2 * math.pi * 4.0 * (u - 0.5))
        w2 = 0.5 + 0.5 * math.cos(2 * math.pi * 7.0 * (u - 0.5) + 0.9)
        return (0.006 + 0.046 * below ** 0.9) * (0.75 * w + 0.25 * w2)

    step = 360.0 / G.COUNT
    cache = {}

    def at_k(k, z, extra):
        key = (k, round(z, 5), round(extra, 5))
        got = cache.get(key)
        if got is None:
            q = ct13.cape_at(k * step, z, 0.360, extra)
            c = body.TORSO(min(max(max(z, 0.905), 0.78), 1.36))[3]
            d = Vector((q.x, q.y - c, 0.0))
            r = d.length
            if over is not None:
                needs = [over(k * step, z)]
                for i in range(1, 13):
                    dz = 0.02 * i
                    below, above = over(k * step, z - dz), over(k * step, z + dz)
                    needs += [None if below is None else below - 0.55 * dz, None if above is None else above - 0.30 * dz]
                needs = [n for n in needs if n is not None]
                if needs and max(needs) + extra > r:
                    r = max(needs) + extra
            got = cache[key] = (d.normalized(), r)
        return got

    def surf(u, z, extra=0.0):
        theta = 180.0 + (u - 0.5) * 2 * half(z)
        k0 = math.floor(theta / step)
        f = theta / step - k0
        zc = max(z, 0.360)
        d0, r0 = at_k(k0, zc, extra)
        d1, r1 = at_k(k0 + 1, zc, extra)
        d = d0.lerp(d1, f).normalized()
        r = r0 + (r1 - r0) * f + fold(u, z)
        # below the calves it falls on, flaring a little, and its foot runs back over the ground (the train)
        low = smoothstep(0.360, 0.0, z)
        r += 0.040 * low
        c = body.TORSO(min(max(max(z, 0.905), 0.78), 1.36))[3]
        q = Vector((0.0, c, z)) + d * r
        back = max(0.0, -math.cos(math.radians(theta))) ** 1.5
        q.y += TRAIN * back * smoothstep(0.16, 0.0, z) ** 1.6
        if z < 0.92:
            q = G.clear_legs(q, 0.044)
        return q

    us = [0.0, side_band] + [side_band + (1 - 2 * side_band) * j / (cols - 1) for j in range(1, cols - 1)] + [1 - side_band, 1.0]

    def column(u):
        hem = G.unlift(hem_of(u))
        z0, z1 = top - top_band, hem + hem_band
        zs = [top, top - top_band] + [z0 + (z1 - z0) * i / (rows - 1) for i in range(1, rows - 1)] + [z1, hem]
        return [L(surf(u, z)) for z in zs]
    cols_pts = [column(u) for u in us]
    grid = [[cols_pts[j][i] for j in range(len(us))] for i in range(len(cols_pts[0]))]
    made = [im.add(r) for r in grid]
    last_row, last_col = len(made) - 2, len(us) - 2
    for i, (a, b) in enumerate(zip(made, made[1:])):
        mats = [gold if (i in (0, last_row) or j in (0, last_col)) else cloth for j in range(len(us) - 1)] if tier >= 1 else None
        im.bridge(a, b, cloth, closed=False, mats=mats)
    out.append(P(im, rule, 40.0))
    if tier >= 2:
        n_fl = 13
        width = 0.68
        tall = 0.095 if tier >= 4 else 0.070

        def on_cape(x, z):
            u = min(max(0.5 + x / width, 0.0), 1.0)
            base = G.unlift(hem_of(u)) + hem_band - 0.004
            p, q = L(surf(u, base + z, 0.0030)), L(surf(u, base + z, 0.0130))
            return p, (q - p).normalized()

        def x_of(frac):
            return (side_band + (1 - 2 * side_band) * frac - 0.5) * width
        span = x_of(1.0) - x_of(0.0)
        pitch = span / n_fl
        flames = IM("hmr.cape-flames")
        F.plate_xz(flames, [(x_of(0.0), 0.0), (x_of(1.0), 0.0), (x_of(1.0), 0.010), (x_of(0.0), 0.010)], 0.0018, 0.0005, gold, y=-0.0009)
        for i in range(n_fl):
            cx = x_of(0.0) + pitch * (i + 0.5)
            big = i % 2 == 0
            hgt = tall if big else tall * 0.62
            wide = pitch * (1.30 if big else 1.05)
            F.plate_xz(flames, flame_outline(hgt, wide), 0.0018 if big else 0.0016, 0.0005, gold, at=(cx, 0.004), y=-0.0009 if big else -0.0008)
        out.append(P(ct13.wrapped(flames, on_cape), rule, 40.0))
        for i in range(0, n_fl, 2):
            cx = x_of(0.0) + pitch * (i + 0.5)
            if tier >= 3:
                piece = ruby_lozenge(m, 0.0130, 0.0180, f"hmr.cape-lozenge-{i}")

                def at(px, pz, cx=cx):
                    return on_cape(cx + px, 0.020 + pz)
                out.append(P(ct13.wrapped(piece, at), rule, 40.0))
            if tier >= 4:
                heart = IM(f"hmr.cape-heart-{i}")
                F.plate_xz(heart, flame_outline(tall * 0.44, pitch * 0.50), 0.0012, 0.0003, m["glow"], y=-0.0024)

                def at(px, pz, cx=cx):
                    return on_cape(cx + px, tall * 0.36 + pz)
                out.append(P(ct13.wrapped(heart, at), rule, 40.0))
    out += hmroyal13.clasps(m, tier, clasp_z, clasp_deg, clasp_g)
    return out


# ------------------------------------------------------------------------------------------------ the groin

def _tp(z, degrees, g, hull=True):
    f = (degrees % 360.0) / 360.0 * G.COUNT
    k0 = int(math.floor(f)) % G.COUNT
    k1 = (k0 + 1) % G.COUNT
    return G.trunk_point(z, k0, g, hull=hull).lerp(G.trunk_point(z, k1, g, hull=hull), f - math.floor(f))


APRON_HALF = 31.0   # the groin mail's half width round the front (degrees)


def groin_apron(m, g, top=0.890, hem=0.690, legs=0.014, name="hmr.mail-apron"):
    """Mail at the front between the thighs, under the short skirt (the lining showed there once the skirt was cut
    short): hung from the body's own ring, falling straight below the belly, clear of the legs."""
    from arm13 import mail
    im = IM(name)
    cy = body.TORSO(top)[3]

    def ring(t, e):
        z = top + (hem - top) * t
        points = []
        for j in range(15):
            degrees = -APRON_HALF + 2 * APRON_HALF * j / 14
            p = _tp(max(z, 0.845), degrees, g + e, hull=False)
            p = Vector((p.x, p.y - 0.004 * smoothstep(0.845, hem, z), z))
            p = p.lerp(G.clear_legs(p, legs + e), smoothstep(0.86, 0.82, z))
            points.append(L(p))
        return points, L((0, cy, z))
    mail(im, ring, 0.0, 1.0, 7, m["steel"], scallops=6, closed=False)
    return P(im, "hanging", 40.0)


# ------------------------------------------------------------------------------------------------ the three armours

OLD = ("hm.pauldron", "hm.spaulder", "hm.cape", "hm.clasp")


class short_skirt:
    """Within it, Hellmade's crimson skirt (and the cape's clearance of it) ends at SKIRT_HEM; rt13's mail skirt and
    hmroyal13's cape are kept out of the build (the remake's own are added)."""
    def __enter__(self):
        import rt13
        self.saved = (hm13.SKIRT_HEM, rt13.mail_skirt, hmroyal13.cape, hm13.TASSETS)
        hm13.SKIRT_HEM = SKIRT_HEM
        hm13.TASSETS = TASSETS
        hm13._profiles.clear()
        inner = rt13.mail_skirt

        def mail_skirt(mat, top, hem, *a, **k):
            return inner(mat, top, max(hem, MAIL_HEM), *a, **k)
        rt13.mail_skirt = mail_skirt
        self.capes = []

        def no_cape(m, tier, **k):
            self.capes.append(k)
            return []
        hmroyal13.cape = no_cape
        return self

    def __exit__(self, *exc):
        import rt13
        hm13.SKIRT_HEM, rt13.mail_skirt, hmroyal13.cape, hm13.TASSETS = self.saved
        hm13._profiles.clear()
        return False


def _remade(build, ctx, tier, kind):
    with short_skirt() as s:
        out = build(ctx, tier)
    out = [p for p in out if "obj" in p or not p["im"].name.startswith(OLD)]
    m = materials(tier)
    out += throne_shoulders(m, tier)
    if kind == "full-plate":
        out.append(groin_apron(m, 0.0120, hem=0.630))
    elif kind == "splint-mail":
        out.append(groin_apron(m, 0.0150, hem=0.640, legs=0.024))
    k = dict(s.capes[0]) if s.capes else {}
    with short_skirt():
        out += cape(m, tier, **k)
    return out


def full_plate(ctx, tier):
    return _remade(hm13.full_plate, ctx, tier, "full-plate")


def chainmail(ctx, tier):
    return _remade(hm13.chainmail, ctx, tier, "chainmail")


def splint_mail(ctx, tier):
    return _remade(hm13.splint_mail, ctx, tier, "splint-mail")


TYPES = {"full-plate": full_plate, "chainmail": chainmail, "splint-mail": splint_mail}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        if one in TYPES:
            out += TYPES[one](ctx, tier)
        else:
            import sh13
            out += [{"im": im, "rule": "bone:forearm.L", "sharp": 34.0, "socket": "socket.shield.L"} for im in sh13.SHIELDS[one](tier, maker=MAKER)]
    return out
