# sh13.py: shields (GM3 step 13, the manager's scratch): rigid items in the shield socket's frame (rig.py 73:
# Y along the forearm, Z out of the face from the arm's outer side; the shield's top toward +X, its point toward -X),
# its face bowed about the forearm (gear.py's `place`). Parts: the face (wood or metal), the rim (metal), the grip
# (leather or wood) on its back; the maker's mark modelled on a kite's or a tower's face (Q14).
import math

from mathutils import Matrix, Vector

import arm13  # noqa: F401  (the cloths and leathers among the forge's threads)
import forge as F
import itemkit as K
from itemkit import IM, MOVE, ROT, smoothstep

# the sheets' faces: wood at the first two steps, the maker's metals from rare up (a face is wood or metal)
FACE_LADDER = ["oakwood", "reinforced-wood", "blacksteel", "vulcan-alloy", "star-metal"]
METAL_LADDER = ["iron", "damascus-steel", "blacksteel", "vulcan-alloy", "star-metal"]
GRIP_LADDER = ["boiled-leather", "wolfhide", "wyvern-hide", "drakehide", "dragonhide"]


class Bow:
    """The face's bow: (u across, v down from the top edge, lift out of the face) to the socket's frame."""

    def __init__(self, curve, off, top_v=0.0):
        self.curve, self.off, self.top_v = curve, off, top_v

    def __call__(self, u, v, lift=0.0):
        a = u / self.curve
        r = self.curve + lift
        return Vector((-(v - self.top_v), -r * math.sin(a), r * math.cos(a) - self.curve + self.off))


def slab_bowed(im, outline, bow, lift, thick, mat, centre, shares=(0.80, 0.58, 0.36, 0.16), side=None):
    """A plate cut from an outline [(u, v)] laid on the bow at `lift`, `thick` deep (back toward the arm), filled to
    `centre` in rings."""
    def rings(l):
        out = [[bow(u, v, l) for u, v in outline]]
        for s in shares:
            out.append([bow(centre[0] + (u - centre[0]) * s, centre[1] + (v - centre[1]) * s, l) for u, v in outline])
        return out
    front = [im.add(r) for r in rings(lift)]
    back = [im.add(r) for r in rings(lift - thick)]
    for a, b in zip(front, front[1:]):
        im.bridge(a, b, mat)
    hub_f = bow(centre[0], centre[1], lift)
    hub_b = bow(centre[0], centre[1], lift - thick)
    im.fan(front[-1], tuple(hub_f), mat)
    for a, b in zip(back, back[1:]):
        im.bridge(b, a, mat)
    im.fan(list(reversed(back[-1])), tuple(hub_b), mat)
    im.bridge(back[0], front[0], side or mat)


def band_bowed(im, outer, inner, bow, lift, thick, mat):
    """A rim: the band between two outlines (same count), `thick` deep."""
    of, inf = im.add([bow(u, v, lift) for u, v in outer]), im.add([bow(u, v, lift) for u, v in inner])
    ob, ib = im.add([bow(u, v, lift - thick) for u, v in outer]), im.add([bow(u, v, lift - thick) for u, v in inner])
    im.bridge(of, inf, mat)
    im.bridge(ib, ob, mat)
    im.bridge(ob, of, mat)
    im.bridge(inf, ib, mat)


def clip_strip(outline, u0, u1):
    """The part of a closed outline [(u, v)] between u0 and u1 (Sutherland-Hodgman on the strip's two sides)."""
    def cut(points, keep, at):
        out = []
        for i in range(len(points)):
            a, b = points[i - 1], points[i]
            ka, kb = keep(a), keep(b)
            if kb:
                if not ka:
                    out.append(at(a, b))
                out.append(b)
            elif ka:
                out.append(at(a, b))
        return out

    def cross(u):
        return lambda a, b: (u, a[1] + (b[1] - a[1]) * (u - a[0]) / (b[0] - a[0]))
    pts = cut(outline, lambda p: p[0] >= u0, cross(u0))
    return cut(pts, lambda p: p[0] <= u1, cross(u1)) if pts else []


def face_slab(im, outline, bow, lift, thick, m, centre, planks=0, gap=0.0040):
    """The face: one plate (metal), or wooden planks side by side with a dark gap between them over a backing."""
    if not m["wooden"] or planks < 2:
        slab_bowed(im, outline, bow, lift, thick, m["wood"] if m["wooden"] else m["plate"], centre)
        return
    us = [u for u, v in outline]
    lo, hi = min(us), max(us)
    step = (hi - lo) / planks
    slab_bowed(im, scaled(outline, 0.985, centre), bow, lift - thick * 0.55, thick * 0.45, m["wood_deep"], centre)
    for i in range(planks):
        piece = clip_strip(outline, lo + step * i + gap / 2, lo + step * (i + 1) - gap / 2)
        if len(piece) < 3:
            continue
        # more points along the long sides, so the plank bows with the face
        dense = []
        for j in range(len(piece)):
            a, b = piece[j], piece[(j + 1) % len(piece)]
            n = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) / 0.03))
            dense += [(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(n)]
        cu = sum(p[0] for p in dense) / len(dense)
        cv = sum(p[1] for p in dense) / len(dense)
        slab_bowed(im, dense, bow, lift, thick * 0.6, m["wood"], (cu, cv), shares=(0.66, 0.33))


def scaled(outline, s, centre):
    return [(centre[0] + (u - centre[0]) * s, centre[1] + (v - centre[1]) * s) for u, v in outline]


def inset_outline(outline, d):
    return K.inset(outline, d)


def laid(bow, u, v, lift):
    """A matrix laying a flat badge (X across, Z up the shield, -Y out of the face... as plate_xz makes it) on the face
    at (u, v): its X along the bow's across, its Z toward the shield's top, its -Y out."""
    p = bow(u, v, lift)
    a = u / bow.curve
    across = Vector((0.0, -math.cos(a), -math.sin(a)))
    out = Vector((0.0, -math.sin(a), math.cos(a)))
    up = Vector((1.0, 0.0, 0.0))
    m = Matrix((across, -out, up)).transposed().to_4x4()
    m.translation = p
    return m


def roundtable_mark(m, size, tier):
    """Roundtable's mark (FA 555): a blue disc ringed in gold, the brown table in a gold rim, twelve seats round it, and
    a sword upright through it; laid flat in XZ (out toward -Y)."""
    im = IM("mark")
    r = size / 2
    gold = m["gold"] if tier >= 2 else m["edge"]
    F.plate_xz(im, [(r * math.cos(2 * math.pi * k / 48), r * math.sin(2 * math.pi * k / 48)) for k in range(48)], 0.0030, 0.0008, "rt.field")
    K.torus(im, r * 0.97, 0.0030 * size / 0.2, gold, seg=48, around=8, matrix=ROT("X", 90) @ MOVE(0, 0, 0.0016))
    t = r * 0.58
    F.plate_xz(im, [(t * math.cos(2 * math.pi * k / 40), t * math.sin(2 * math.pi * k / 40)) for k in range(40)], 0.0050, 0.0010, "rt.table")
    K.torus(im, t, 0.0024 * size / 0.2, gold, seg=40, around=8, matrix=ROT("X", 90) @ MOVE(0, 0, 0.0028))
    seat = 0.075 * size
    for i in range(12):
        a = 2 * math.pi * i / 12
        piece = IM("seat")
        F.plate_xz(piece, K.rounded([(-seat * 0.36, -seat * 0.5), (seat * 0.36, -seat * 0.5), (seat * 0.36, seat * 0.5), (-seat * 0.36, seat * 0.5)],
                                    seat * 0.12), 0.0044, 0.0008, m["gem"] if tier >= 4 else gold)
        im.merge(piece, MOVE(r * 0.79 * math.cos(a), 0.0, r * 0.79 * math.sin(a)) @ ROT("Y", -math.degrees(a) + 90))
    # the sword: blade from near the top through the table, a cross, the grip
    s = size / 26.0
    blade = [(0.0, 12.5 * s), (1.2 * s, 10.0 * s), (1.2 * s, -4.5 * s), (-1.2 * s, -4.5 * s), (-1.2 * s, 10.0 * s)]
    F.plate_xz(im, blade, 0.0068, 0.0012, m["edge"])
    F.plate_xz(im, K.rounded([(-3.6 * s, -6.0 * s), (3.6 * s, -6.0 * s), (3.6 * s, -4.5 * s), (-3.6 * s, -4.5 * s)], 0.4 * s), 0.0072, 0.0010, gold)
    F.plate_xz(im, [(-1.2 * s, -9.5 * s), (1.2 * s, -9.5 * s), (1.2 * s, -6.0 * s), (-1.2 * s, -6.0 * s)], 0.0066, 0.0010, "rt.belt")
    return im


def crown_badge(m, wide):
    """A gold crown laid flat (XZ, out toward -Y): a band with five points, beads on the points, three stones."""
    im = IM("crown")
    w, band, tall = wide / 2, wide * 0.16, wide * 0.42
    outline = [(-w, 0.0), (w, 0.0), (w, band)]
    tips = 5
    for k in range(tips * 2 + 1):
        x = w - (2 * w) * k / (tips * 2)
        top = band + (tall if k % 2 == 0 else tall * 0.30)
        outline.append((x * (0.92 if k % 2 == 0 else 1.0), top if k not in (0, tips * 2) else band + tall * 0.9))
    outline.append((-w, band))
    F.plate_xz(im, outline, 0.0050, 0.0012, m["gold"])
    for k in range(0, tips * 2 + 1, 2):
        x = (w - (2 * w) * k / (tips * 2)) * 0.92
        top = band + (tall if k not in (0, tips * 2) else tall * 0.9)
        K.bead(im, (x, -0.0052, top + 0.006), 0.0065, m["gold"], seg=10)
    for x in (-w * 0.55, 0.0, w * 0.55):
        K.gem(im, (x, -0.0050, band * 0.5), band * 0.36, facets=6, mat=m["gem"], back=False, axis_matrix=ROT("X", 90))
    return im


def gem_ring(m, bow, u, v, radius, lift, count=12):
    """A gold ring about the mark set with stones (legendary)."""
    im = IM("rt.gem-ring")
    pts = [bow(u + radius * math.sin(2 * math.pi * k / 96), v - radius * math.cos(2 * math.pi * k / 96), lift) for k in range(97)]
    K.tube(im, pts, 0.0050, seg=8, mat=m["gold"], caps=False, flat=0.5, reference=(0, 0, 1))
    for k in range(count):
        a = 2 * math.pi * (k + 0.5) / count
        p = bow(u + radius * math.sin(a), v - radius * math.cos(a), lift + 0.003)
        q = bow(u + radius * math.sin(a), v - radius * math.cos(a), lift + 0.010)
        d = (q - p).normalized()
        axis = d.to_track_quat("Z", "X").to_matrix().to_4x4()
        K.gem(im, p, 0.0090, facets=8, mat=m["gem"], back=False, axis_matrix=axis)
    return im


def materials(tier, maker="roundtable"):
    # keys by tier: a sheet builds every tier in one scene, and the kit keeps a material by its key and role
    face_wood = F.Part(f"face{tier}", maker, FACE_LADDER[tier], tier)
    face_metal = F.Part(f"plate{tier}", maker, METAL_LADDER[tier], tier)
    rim = F.Part(f"rim{tier}", maker, METAL_LADDER[tier], tier)
    grip = F.Part(f"grip{tier}", maker, GRIP_LADDER[tier], tier)
    K.material("dw.gold", "#f0c860", "#a8782c", band=0.30, shine=("#fff2c0", 0.40, 0.40))
    K.material("rt.field", "#3f60b4", "#283f80", band=0.30)
    K.material("rt.table", "#8a5a36", "#5a3822", band=0.30)
    K.material("rt.belt", "#7a5034", "#4a2e1e", band=0.30)
    return dict(wooden=face_wood.kind == "wood", wood=face_wood.m("body"), wood_deep=face_wood.m("deep"), plate=face_metal.m("body"), steel=rim.m("body"), edge=rim.m("edge"), gold=rim.m("trim"),
                gem=rim.m("gem" if maker != "outlaw" else "rune"), deep=rim.m("deep"), band=rim.m("edge") if face_wood.kind == "metal" else rim.m("body"), grip=grip.m("body"), trim=rim.m("body") if tier == 0 else rim.m("edge") if tier == 1 else rim.m("trim"),
                stud=rim.m("body") if tier == 0 else rim.m("trim") if tier == 1 else "dw.gold", maker=maker)


def mark_of(m, size, tier):
    if m["maker"] == "dwarven":
        import marks13
        return marks13.dwarven_mark(m, size, tier)
    return roundtable_mark(m, size, tier)


def riveted_band(im, m, bow, v, u0, u1, lift, radius=0.011, every=0.05):
    """A flat iron band across the face, riveted (Dwarven)."""
    n = max(int((u1 - u0) / 0.02), 4)
    K.tube(im, [bow(u0 + (u1 - u0) * j / n, v, lift) for j in range(n + 1)], radius, seg=10, mat=m["band"], flat=0.45, reference=(0, 0, 1))
    count = max(int((u1 - u0) / every), 2)
    for j in range(count + 1):
        K.bead(im, bow(u0 + (u1 - u0) * j / count, v, lift + radius * 0.45 + 0.0012), 0.0042, m["stud"], seg=8)


def corner_sheaths(im, m, bow, outline, picks, lift):
    """Gilt sheaths over the rim at the corners (Dwarven, from epic): runs of the outline's points."""
    for run in picks:
        K.tube(im, [bow(*outline[k % len(outline)], lift) for k in run], 0.0105, seg=10, mat="dw.gold", flat=0.55, reference=(0, 0, 1))


def grip_back(im, m, bow, v0, v1, lift):
    """The enarmes on the back: two leather straps across the forearm and a pad."""
    for v in (v0, v1):
        pts = [bow(u, v, lift - 0.012 - 0.026 * math.cos(math.pi * u / 0.16) ** 2 * (abs(u) < 0.08)) for u in [-0.10 + 0.20 * j / 12 for j in range(13)]]
        K.tube(im, pts, 0.010, seg=8, mat=m["grip"], flat=0.30, reference=(0, 0, 1))


def kite(tier, maker="roundtable"):
    if maker == "dwarven":
        import dwsh13          # the user's Q76: Dwarven's own, angular shields
        return dwsh13.kite(tier)
    if maker == "church-of-talos":
        import ctsh13          # the user's Q81: jagged storm shapes
        return ctsh13.kite(tier)
    if maker == "hearthforge":
        import hfsh13          # the user's Q118: arched, fluted metal
        return hfsh13.kite(tier)
    if maker == "hellmade":
        import hmsh13          # the user's Q127/Q128: flame-cut rims on a crimson enamel field
        return hmsh13.kite(tier)
    if maker == "outlaw":
        import oush13          # the user's Q255/Q256: stolen and defaced
        return oush13.kite(tier)
    m = materials(tier, maker)
    wide, high = 0.50, 0.90
    bow = Bow(0.62, 0.090, top_v=0.30 * high)

    def outline(scale=1.0):
        pts = []
        half = wide / 2 * scale
        for i in range(17):
            t = i / 16
            u = -half + 2 * half * t
            pts.append((u, (0.0 - 0.050 * math.sin(math.pi * t)) * scale))       # the top arched up
        for i in range(1, 25):
            t = i / 24
            w = half * (1 - t ** 1.9) * (1 + 0.10 * math.sin(math.pi * min(t / 0.45, 1.0)))
            pts.append((w, high * scale * t))
        for i in range(23, 0, -1):
            t = i / 24
            w = half * (1 - t ** 1.9) * (1 + 0.10 * math.sin(math.pi * min(t / 0.45, 1.0)))
            pts.append((-w, high * scale * t))
        return pts
    centre = (0.0, 0.30 * high)
    parts = []
    face = IM("rt.kite-face")
    out = outline()
    face_slab(face, scaled(out, 0.965, centre), bow, 0.0, 0.016, m, centre, planks=6)
    parts.append(face)
    rim = IM("rt.kite-rim")
    band_bowed(rim, out, scaled(out, 0.935, centre), bow, 0.004, 0.024, m["band"])
    if tier >= 1:
        for k in range(0, len(out), 3):
            u, v = out[k]
            uu, vv = centre[0] + (u - centre[0]) * 0.95, centre[1] + (v - centre[1]) * 0.95
            K.bead(rim, bow(uu, vv, 0.0062), 0.0046, m["trim"], seg=8)
    parts.append(rim)
    if tier >= 2:
        band = IM("rt.kite-band")
        band_bowed(band, scaled(out, 0.905, centre), scaled(out, 0.880, centre), bow, 0.0035, 0.004, m["gold"])
        parts.append(band)
    mark = IM("rt.kite-mark")
    size = 0.26 + 0.01 * tier
    mv = 0.35
    mark.merge(mark_of(m, size, tier), laid(bow, 0.0, mv, 0.0030))
    parts.append(mark)
    if maker == "dwarven":
        bands = IM("dw.kite-bands")
        for v in (0.085, 0.640):
            t = v / high
            w = wide / 2 * (1 - max(t, 0.0) ** 1.9) * (1 + 0.10 * math.sin(math.pi * min(max(t, 0.0) / 0.45, 1.0))) * 0.90
            riveted_band(bands, m, bow, v, -w, w, 0.0040)
        if tier >= 3:
            n = len(out)
            corner_sheaths(bands, m, bow, out, [[n - 3, n - 2, n - 1, 0, 1, 2, 3], range(13, 20), range(36, 45)], 0.0070)
        parts.append(bands)
    elif tier >= 3:
        crown = IM("rt.kite-crown")
        crown.merge(crown_badge(m, 0.150), laid(bow, 0.0, mv - size / 2 - (0.040 if tier >= 4 else 0.010), 0.0030))
        parts.append(crown)
    if tier >= 4:
        parts.append(gem_ring(m, bow, 0.0, mv, size / 2 + 0.026, 0.0034))
    back = IM("rt.kite-grip")
    grip_back(back, m, bow, 0.24, 0.44, -0.016)
    parts.append(back)
    return parts


def tower(tier, maker="roundtable"):
    if maker == "dwarven":
        import dwsh13          # the user's Q76: Dwarven's own, angular shields
        return dwsh13.tower(tier)
    if maker == "church-of-talos":
        import ctsh13          # the user's Q81: jagged storm shapes
        return ctsh13.tower(tier)
    if maker == "hearthforge":
        import hfsh13          # the user's Q118: arched, fluted metal
        return hfsh13.tower(tier)
    if maker == "hellmade":
        import hmsh13          # the user's Q127/Q128: flame-cut rims on a crimson enamel field
        return hmsh13.tower(tier)
    if maker == "outlaw":
        import oush13          # the user's Q255/Q256: stolen and defaced
        return oush13.tower(tier)
    m = materials(tier, maker)
    wide, high = 0.58, 1.08
    bow = Bow(0.42, 0.092, top_v=0.45 * high)

    def outline(scale=1.0):
        pts = []
        half, r = wide / 2 * scale, 0.05 * scale
        corners = [(half - r, -r + 0.0 * scale), (half - r, high * scale - r), (-half + r, high * scale - r), (-half + r, r - 0.0 * scale)]
        # a rounded rectangle, its top edge stepped up in the middle (a pavise's)
        for c, (cu, cv) in enumerate([(half - r, r), (half - r, high * scale - r), (-half + r, high * scale - r), (-half + r, r)]):
            for j in range(7):
                a = math.radians(-90 + 90 * c + 90 * j / 6)
                pts.append((cu + r * math.cos(a) * (1 if c in (0, 1) else 1), cv + r * math.sin(a) * (1 if c in (1, 2) else 1)))
        return pts

    def outline_r(scale=1.0):
        half, r = wide / 2 * scale, 0.05 * scale
        pts = []
        cs = [((half - r, r), -90), ((half - r, high * scale - r), 0), ((-half + r, high * scale - r), 90), ((-half + r, r), 180)]
        for (cu, cv), start in cs:
            for j in range(7):
                a = math.radians(start + 90 * j / 6)
                pts.append((cu + r * math.cos(a), cv + r * math.sin(a)))
        return [(u, v - 0.0) for u, v in pts]
    centre = (0.0, high / 2)
    out = [(u, v) for u, v in outline_r()]
    parts = []
    face = IM("rt.tower-face")
    face_slab(face, scaled(out, 0.97, centre), bow, 0.0, 0.018, m, centre, planks=7)
    parts.append(face)
    rim = IM("rt.tower-rim")
    band_bowed(rim, out, scaled(out, 0.945, centre), bow, 0.004, 0.026, m["band"])
    parts.append(rim)
    ridge = IM("rt.tower-ridge")
    if maker == "dwarven":
        for v in (0.11, high * 0.74, high - 0.11):
            riveted_band(ridge, m, bow, v, -wide / 2 * 0.93, wide / 2 * 0.93, 0.0040, radius=0.013)
    else:
        K.tube(ridge, [bow(0.0, v, 0.004) for v in [0.035 + (high - 0.07) * j / 20 for j in range(21)]], 0.012, seg=10, mat=m["band"], flat=0.5,
               reference=(0, 0, 1))
        for v in (0.15, high - 0.15):
            K.tube(ridge, [bow(u, v, 0.004) for u in [-wide / 2 * 0.94 + wide * 0.94 * j / 20 for j in range(21)]], 0.010, seg=10, mat=m["band"],
                   flat=0.5, reference=(0, 0, 1))
    if tier >= 1:
        for k in range(0, len(out), 2):
            u, v = out[k]
            K.bead(ridge, bow(centre[0] + (u - centre[0]) * 0.958, centre[1] + (v - centre[1]) * 0.958, 0.0066), 0.0050, m["trim"], seg=8)
    parts.append(ridge)
    if tier >= 2:
        band = IM("rt.tower-band")
        band_bowed(band, scaled(out, 0.915, centre), scaled(out, 0.895, centre), bow, 0.0035, 0.004, m["gold"])
        parts.append(band)
    mark = IM("rt.tower-mark")
    size = 0.30 + 0.01 * tier
    mark.merge(mark_of(m, size, tier), laid(bow, 0.0, high * 0.40, 0.0105 if maker != "dwarven" else 0.0040))
    parts.append(mark)
    if maker == "dwarven":
        if tier >= 3:
            sheaths = IM("dw.tower-sheaths")
            corner_sheaths(sheaths, m, bow, out, [range(k * 7, k * 7 + 7) for k in range(4)], 0.0072)
            parts.append(sheaths)
    elif tier >= 3:
        crown = IM("rt.tower-crown")
        crown.merge(crown_badge(m, 0.170), laid(bow, 0.0, high * 0.40 - size / 2 - (0.040 if tier >= 4 else 0.010), 0.0110))
        parts.append(crown)
    if tier >= 4:
        parts.append(gem_ring(m, bow, 0.0, high * 0.40, size / 2 + 0.026, 0.0115))
    back = IM("rt.tower-grip")
    grip_back(back, m, bow, high * 0.40, high * 0.60, -0.018)
    parts.append(back)
    return parts


def buckler(tier, maker="roundtable"):
    if maker == "dwarven":
        import dwsh13          # the user's Q76: Dwarven's own, angular shields
        return dwsh13.buckler(tier)
    if maker == "church-of-talos":
        import ctsh13          # the user's Q81: jagged storm shapes
        return ctsh13.buckler(tier)
    if maker == "hearthforge":
        import hfsh13          # the user's Q118: arched, fluted metal
        return hfsh13.buckler(tier)
    if maker == "hellmade":
        import hmsh13          # the user's Q127/Q128: flame-cut rims on a crimson enamel field
        return hmsh13.buckler(tier)
    if maker == "outlaw":
        import oush13          # the user's Q255/Q256: stolen and defaced
        return oush13.buckler(tier)
    m = materials(tier, maker)
    radius = 0.175
    bow = Bow(10.0, 0.070, top_v=0.0)
    parts = []
    face = IM("rt.buckler-face")
    # a shallow dome: profile rings out from the boss
    lay = MOVE(0.0, 0.0, 0.070)
    profile = []
    for j in range(13):
        s = j / 12
        r = 0.050 + (radius - 0.050) * s
        h = 0.040 * (1 - s ** 1.6)
        profile.append((r, h))
    rings_f = [face.add([Vector((r * math.cos(2 * math.pi * k / 64), r * math.sin(2 * math.pi * k / 64), 0.070 + h)) for k in range(64)])
               for r, h in profile]
    rings_b = [face.add([Vector((r * math.cos(2 * math.pi * k / 64), r * math.sin(2 * math.pi * k / 64), 0.070 + h - 0.006)) for k in range(64)])
               for r, h in profile]
    for a, b in zip(rings_f, rings_f[1:]):
        face.bridge(a, b, m["plate"])
    for a, b in zip(rings_b, rings_b[1:]):
        face.bridge(b, a, m["plate"])
    face.bridge(rings_b[-1], rings_f[-1], m["plate"])
    face.bridge(rings_f[0], rings_b[0], m["plate"])
    parts.append(face)
    boss = IM("rt.buckler-boss")
    K.lathe(boss, [(0.0, 0.140), (0.016, 0.138), (0.030, 0.131), (0.040, 0.121), (0.046, 0.110), (0.050, 0.106), (0.060, 0.104), (0.062, 0.100), (0.0, 0.100)],
            seg=6 if maker == "dwarven" else 48, mat=m["edge"])
    rim = IM("rt.buckler-rim")
    K.torus(rim, radius, 0.0070, m["edge"], seg=64, around=10, matrix=MOVE(0, 0, 0.070))
    if maker == "dwarven":
        # riveted at every rarity: a ring of studs inside the rim, and a six-sided collar round the boss
        for k in range(12):
            a = 2 * math.pi * (k + 0.5) / 12
            K.bead(rim, (0.152 * math.cos(a), 0.152 * math.sin(a), 0.070 + 0.040 * (1 - ((0.152 - 0.050) / (radius - 0.050)) ** 1.6) + 0.0015),
                   0.0058, m["stud"], seg=8)
        K.lathe(boss, [(0.058, 0.1080), (0.080, 0.1050), (0.080, 0.1115), (0.058, 0.1125), (0.058, 0.1080)], seg=6, mat=m["edge"])
    if tier >= 1:
        K.torus(rim, 0.120, 0.0040, m["trim"], seg=64, around=8, matrix=MOVE(0, 0, 0.070 + 0.040 * (1 - ((0.120 - 0.050) / (radius - 0.050)) ** 1.6) + 0.002))
        for k in range(12) if maker != "dwarven" else ():
            a = 2 * math.pi * k / 12
            K.bead(rim, (0.150 * math.cos(a), 0.150 * math.sin(a), 0.070 + 0.040 * (1 - ((0.150 - 0.050) / (radius - 0.050)) ** 1.6) + 0.002), 0.0050,
                   m["trim"], seg=8)
    if tier >= 2 and maker == "dwarven":
        boss.merge(mark_of(m, 0.064, tier), MOVE(0, 0, 0.1420) @ ROT("Z", -90) @ ROT("X", -90))
    elif tier >= 2:
        lily = IM("lily")
        F.plate_xz(lily, F.lily_full(0.060), 0.0050, 0.0012, m["gold"], at=(0.0, -0.004))
        boss.merge(lily, MOVE(0, 0, 0.1415) @ ROT("Z", -90) @ ROT("X", -90))
        K.torus(boss, 0.061, 0.0032, m["gold"], seg=48, around=8, matrix=MOVE(0, 0, 0.1035))
    if tier >= 4:
        for k in range(12):
            a = 2 * math.pi * k / 12
            K.gem(boss, (0.150 * math.cos(a), 0.150 * math.sin(a), 0.070 + 0.040 * (1 - ((0.150 - 0.050) / (radius - 0.050)) ** 1.6) + 0.004),
                  0.0070, facets=6, mat=m["gem"], back=False)
    parts += [boss, rim]
    back = IM("rt.buckler-grip")
    K.tube(back, [(0.0, -0.06, 0.066), (0.0, -0.03, 0.040), (0.0, 0.03, 0.040), (0.0, 0.06, 0.066)], 0.0090, seg=10, mat=m["grip"])
    parts.append(back)
    return parts


SHIELDS = {"kite-shield": kite, "tower-shield": tower, "buckler": buckler}
