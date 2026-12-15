# arm13.py: what every maker's armour shares (GM3 step 13, the manager's scratch): the ladder's materials, the cloths
# and leathers, the lining over the body's underclothes, gauntlets and sabatons laid over the hands and shoes, and the
# part list's form wear.py reads ({"im", "rule", "sharp"} or {"obj"}).
import math

from mathutils import Matrix, Vector

import body
import forge as F
import fitkit as G
import itemkit as K
from itemkit import IM, MOVE, ROT, smoothstep

# Cloths and leathers in the anime look: lit, shadow (from the old game's base, light and dark, FA 20-55, 573-585).
CLOTHS = {
    "linen": ("#ece3cc", "#b6aa8e"), "wool": ("#c9bfad", "#8f8573"), "silk": ("#d0606e", "#8a2a38"),
    "velvet": ("#7a4a8a", "#46225a"), "steel-thread": ("#d9dde1", "#9aa0a8"), "golden-thread": ("#f2cf66", "#b08a30"),
    "magithread": ("#8ec4ff", "#3f78c0"), "woven-mana": ("#7cbcff", "#3a72c0"), "voidthread": ("#9a70e8", "#52309a"),
    "woven-starlight": ("#fff6cc", "#d8c78a"), "gold-vulcan-thread": ("#f6b456", "#b06a24"), "dragonvein": ("#cc4a3c", "#7a1c16"),
    "rawhide": ("#c29e72", "#86663f"), "boiled-leather": ("#82563a", "#4f3020"), "scalehide": ("#6a9686", "#34584a"),
    "wolfhide": ("#958b82", "#5c534c"), "wyvern-hide": ("#869668", "#4a5634"), "shadowhide": ("#4a4456", "#25212c"),
    "drakehide": ("#b0533a", "#6a2818"), "hellhide": ("#74302a", "#3a1414"), "dragonhide": ("#c65238", "#7a2418"),
}
F.THREADS.update(CLOTHS)

# The ladder the sheets show (a forged armour's materials are the player's; these are one choice per rarity step):
# the main part's metal, the lining's cloth or leather, the fittings' material.
LADDER = [("iron", "wool", "boiled-leather"), ("damascus-steel", "boiled-leather", "iron"), ("blacksteel", "shadowhide", "blacksteel"),
          ("vulcan-alloy", "drakehide", "vulcan-alloy"), ("star-metal", "woven-starlight", "star-metal")]


def part(key, maker, material_id, tier):
    return F.Part(key, maker, material_id, tier)


def P(im, rule, sharp=32.0):
    return {"im": im, "rule": rule, "sharp": sharp}


def arm_piece(pieces, side):
    return pieces["arm" if side == "L" else "arm-right"]


def lining_over(ctx, mat, grow=0.0016):
    """The lining as the body's top and shorts grown a little (they keep the body's weights)."""
    out = []
    for name in ("top", "shorts"):
        source = ctx["pieces"].get(name)
        if source:
            out.append({"obj": ctx["copy_of"](source, lambda i, p: True, grow, mat, f"lining-{name}", ctx["rig"])})
    return out


def arm_lining(ctx, mat, upto=0.40, grow=0.0016):
    """The coat's lining over each upper arm from the shoulder: the arm's own surface grown (its weights kept), so the
    armpit stays covered when the arm is raised (the magenta check found it open under a rigid sleeve's top)."""
    out = []
    for side in ("L", "R"):
        source = arm_piece(ctx["pieces"], side)
        sign = 1 if side == "L" else -1

        def keep(index, p, sign=sign):
            q = G.modelled(p)
            return G.arm_share(Vector((abs(q.x), q.y, q.z))) <= upto and q.x * sign > 0
        out.append({"obj": ctx["copy_of"](source, keep, grow, mat, f"lining-arm.{side}", ctx["rig"])})
    return out


def gauntlets(ctx, mat, grow=0.0030, from_share=0.905):
    """A steel glove over each closed hand and the wrist: the arm piece's points past `from_share` of the arm grown."""
    out = []
    for side in ("L", "R"):
        source = arm_piece(ctx["pieces"], side)
        sign = 1 if side == "L" else -1

        def keep(index, p, sign=sign):
            q = G.modelled(p)
            return G.arm_share(Vector((abs(q.x), q.y, q.z))) >= from_share and q.x * sign > 0
        out.append({"obj": ctx["copy_of"](source, keep, grow, mat, f"gauntlet.{side}", ctx["rig"])})
    return out


def sabatons(ctx, mat, grow=0.0032, top=0.125):
    """Steel shoes over the body's shoes, up to `top` (modelled)."""
    out = []
    for name in ("shoe", "shoe-right"):
        source = ctx["pieces"][name]
        out.append({"obj": ctx["copy_of"](source, lambda i, p: G.modelled(p).z <= top, grow, mat, f"sabaton-{name}", ctx["rig"])})
    return out


def head_box(ctx):
    """The head's extent at rest (built): (centre x, y, the lowest and highest z, half width, half depth) with the ears."""
    pts = []
    for name in ("head", "ear", "ear-right"):
        obj = ctx["pieces"].get(name)
        if obj:
            pts += [obj.matrix_world @ v.co for v in obj.data.vertices]
    xs, ys, zs = [p.x for p in pts], [p.y for p in pts], [p.z for p in pts]
    return dict(cx=0.0, cy=(min(ys) + max(ys)) / 2, z0=min(zs), z1=max(zs), hx=max(abs(min(xs)), max(xs)), front=min(ys), back=max(ys))


def ring_xy(cx, cy, z, rx, ry_front, ry_back, count=64, power=2.2, point=0.0):
    """A rounded oval ring (front toward -Y) with a keel `point` forward at the front."""
    out = []
    for k in range(count):
        a = 2 * math.pi * k / count
        s, c = math.sin(a), math.cos(a)
        x = rx * math.copysign(abs(s) ** (2 / power), s)
        ry = ry_front if c >= 0 else ry_back
        y = -ry * math.copysign(abs(c) ** (2 / power), c)
        y -= point * max(0.0, c) ** 6
        out.append(Vector((cx + x, cy + y, z)))
    return out


# ------------------------------------------------------------------------------------------------ mail

def mail(im, ring, t0, t1, rows, mat, lip=0.0016, scallops=0, sag=0.30, closed=True, inside=None):
    """Mail as rows (the anime way: each row a band whose lower edge stands out by `lip` and steps back in, so ink
    draws a line along every row): ring(t, extra) -> (points, centre) as plate's; rows from t0 to t1; `scallops` round
    a row's lower edge sags in that many curves (a share `sag` of the row's height). One surface (the materials are
    double-sided); `inside` a second material for a lining surface 2 mm in."""
    def edge(t, dt, extra):
        a, ca = ring(t, extra)
        if not scallops:
            return a, ca
        b, _ = ring(t + dt * sag, extra)
        n = len(a)
        out = []
        for k, (p, q) in enumerate(zip(a, b)):
            s = abs(math.sin(math.pi * scallops * k / (n if closed else n - 1)))
            out.append(p.lerp(q, s))
        return out, ca
    dt = (t1 - t0) / rows
    top, _ = ring(t0, 0.0)
    previous = im.add(top)
    first = previous
    for r in range(rows):
        tb = t0 + dt * (r + 1)
        lipped, _ = edge(tb, dt, lip)
        back, _ = edge(tb, dt, 0.0)
        a = im.add(lipped)
        b = im.add(back)
        im.bridge(previous, a, mat, closed=closed)
        im.bridge(a, b, mat, closed=closed)
        previous = b
    return first, previous


# ------------------------------------------------------------------------------------------------ the head's rings

class Head:
    """The head (with its ears and the neck) as rings for a hood: at a built height, the surface's distance from the
    head's axis by angle (rays from the axis), grown."""

    def __init__(self, ctx):
        from mathutils.bvhtree import BVHTree
        pts, polys = [], []
        for name in ("head", "ear", "ear-right", "neck"):
            obj = ctx["pieces"].get(name)
            if not obj:
                continue
            base = len(pts)
            pts += [obj.matrix_world @ v.co for v in obj.data.vertices]
            polys += [tuple(base + i for i in p.vertices) for p in obj.data.polygons]
        self.tree = BVHTree.FromPolygons(pts, polys)
        box = head_box(ctx)
        self.box = box
        self.cy = box["cy"]

    def radius(self, z, degrees, cy=None):
        """How far the surface lies from the axis (x 0, y cy) at a height, toward an angle (0 the front, 90 the left)."""
        cy = self.cy if cy is None else cy
        a = math.radians(degrees)
        d = Vector((math.sin(a), -math.cos(a), 0.0))
        far = Vector((0.0, cy, z)) + d * 0.40
        hit = self.tree.ray_cast(far, -d, 0.40)
        return 0.40 - hit[3] if hit[0] is not None else 0.0

    def ring(self, z, g, count=64, arc=None, smooth=0.0, floor=0.0):
        """The ring at a built height grown by g (a number or a rule of the angle); arc (from, to) in degrees leaves
        it open; `floor` a least radius."""
        if arc:
            angles = [arc[0] + (arc[1] - arc[0]) * k / (count - 1) for k in range(count)]
        else:
            angles = [360.0 * k / count for k in range(count)]
        raw = [max(self.radius(z, a), floor) for a in angles]
        if smooth:
            n = len(raw)
            raw = [(raw[k] * (1 - smooth) + smooth * 0.5 * (raw[(k - 1) % n] + raw[(k + 1) % n])) for k in range(n)]
        out = []
        for a, r in zip(angles, raw):
            grow = g(a) if callable(g) else g
            t = math.radians(a)
            out.append(Vector(((r + grow) * math.sin(t), self.cy - (r + grow) * math.cos(t), z)))
        return out, Vector((0.0, self.cy, z))
