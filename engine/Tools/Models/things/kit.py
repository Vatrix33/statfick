# The things family's kit (GM6 steps C4 to C6; README.md here): a thing being made of pieces, its tones, glass, bodies that a
# picture can be laid on, and the marks laid on them. Built on the weapons' kit (../weapon-parts/itemkit.py: meshes, lathes, tubes).
#
# How glass is drawn without transparency (the engine's cel materials are opaque): the glass is a shell of which only the far
# side is drawn (its faces turned inward, backface culling on), so that what is inside stands in front of its pale far wall and
# the wall shows as a rim around it; the glints on its near side are small marks of their own. Glass casts no shadow, or it would
# keep the sun from what is in it: its materials are the slots ending in ".far", and their tones say so (the engine's
# PaletteTone.CastsNoShadow; Docs/Renderer-3D.md, "Glass").
#
# Axes: x to the right, z up, the front toward -y, in metres; exported as glTF, whose front is then +z.
import colorsys
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import tessellate_polygon

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True  # no __pycache__ in the repo
sys.path.insert(0, os.path.normpath(os.path.join(HERE, "..", "weapon-parts")))
sys.path.insert(0, os.path.normpath(os.path.join(HERE, "..", "..", "BlenderReference")))

import itemkit as K  # noqa: E402
import make_models as MM  # noqa: E402

GOLD, SILVER, COPPER, IRON = "gold", "silver", "copper", "iron"


# ------------------------------------------------------------------------------------------------- colours

def _rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def _hex(rgb):
    return "#" + "".join(f"{round(min(max(c, 0.0), 1.0) * 255):02x}" for c in rgb)


def mix(a, b, share):
    """a toward b, in sRGB."""
    return _hex([x + (y - x) * share for x, y in zip(_rgb(a), _rgb(b))])


def shade(h, deep=0.62):
    """A colour's shadow tone as the study makes them (Docs/Game/Style.md, "Shading"): darker, a little richer, and leaning
    toward violet, never mixed toward black."""
    hue, sat, value = colorsys.rgb_to_hsv(*_rgb(h))
    step = ((0.72 - hue + 0.5) % 1.0) - 0.5
    hue = (hue + max(-0.045, min(0.045, step * 0.12))) % 1.0
    return _hex(colorsys.hsv_to_rgb(hue, min(1.0, sat * 1.12 + 0.05), value * (deep + 0.06)))


def bright(h, share=0.42):
    """A colour's light tone: toward a warm white."""
    return mix(h, "#fffbe6", share)


class Tones(dict):
    """A thing's tones by slot: lit, shadow, band, and where there are some a hard highlight and a glow; glass and what is airy (steam, sparks) cast no shadow."""

    def tone(self, slot, lit, shadow=None, band=0.30, shine=None, glow=None, airy=False):
        self[slot] = {"lit": lit, "shadow": shadow or shade(lit), "band": band}
        if shine:
            self[slot]["shine"] = list(shine)
        if glow and glow[1] > 0:
            self[slot]["glow"] = list(glow)
        if airy or slot.endswith(".far"):
            self[slot]["castsNoShadow"] = True
        return slot

    def flat(self, slot, colour, glow=None, airy=False):
        """One tone, whatever the light does."""
        return self.tone(slot, colour, colour, glow=glow, airy=airy)


METALS = {
    # As the study's gold and steel (Style.md, "The palettes"); copper and iron of the same kind.
    GOLD: ("#f0c75e", "#b98237", ("#fff3c2", 0.30, 0.9)),
    SILVER: ("#dfe6ee", "#8f9db3", ("#ffffff", 0.30, 0.9)),
    COPPER: ("#d98a5a", "#94503c", ("#ffd9b8", 0.32, 0.9)),
    IRON: ("#8d929c", "#555a68", ("#e6ebf2", 0.32, 0.9)),
}


# ------------------------------------------------------------------------------------------------- curves

def smooth(points, per=8, closed=False):
    """A curve through points (Catmull-Rom). A point given with a third value True is a corner."""
    pts = [(p[0], p[1]) for p in points]
    corner = [len(p) > 2 and bool(p[2]) for p in points]
    n = len(pts)
    out = []
    for i in range(n if closed else n - 1):
        p1, p2 = pts[i], pts[(i + 1) % n]
        p0 = pts[i - 1] if (closed or i > 0) and not corner[i] else p1
        p3 = pts[(i + 2) % n] if (closed or i + 2 < n) and not corner[(i + 1) % n] else p2
        for k in range(per):
            t = k / per
            out.append(tuple(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)
                             for a, b, c, d in zip(p0, p1, p2, p3)))
    if not closed:
        out.append(pts[-1])
    return out


def lerp(a, b, t):
    return a + (b - a) * t


# How far a flat face may lie off the round it stands for, in a thing's units (a flask is some two wide): half a pixel in the
# details' picture. The number of faces round everything comes from it; what is small inside its own ink may lie off half more.
EVEN = 0.004


def around(radius, even=EVEN):
    """How many flat faces go round a circle of this radius."""
    return max(6, 2 * math.ceil(math.pi / math.acos(1 - min(even / radius, 0.5)) / 2))


def thinned(points, even=EVEN * 0.75):
    """A curve with the points left out that it hardly bends at: what is left lies no farther off than `even`."""
    if len(points) < 3:
        return list(points)
    (x0, z0), (x1, z1) = points[0], points[-1]
    dx, dz = x1 - x0, z1 - z0
    length = math.hypot(dx, dz)
    off = [abs((x - x0) * dz - (z - z0) * dx) / length if length > 1e-9 else math.hypot(x - x0, z - z0) for x, z in points]
    k = max(range(len(points)), key=off.__getitem__)
    if off[k] <= even:
        return [points[0], points[-1]]
    return thinned(points[:k + 1], even)[:-1] + thinned(points[k:], even)


# ------------------------------------------------------------------------------------------------- a thing

class Thing:
    """A thing being made: its pieces (itemkit's IM meshes, each with what kind of piece it is) and its tones."""

    def __init__(self, name, scale=1.0):
        self.name = name
        self.scale = scale
        self.tones = Tones()
        self.pieces = []

    def piece(self, sharp=35.0):
        """A piece inked as everything is."""
        return self._piece(sharp, False, False)

    def far_side(self, sharp=35.0):
        """A piece of which only the far side is drawn: glass."""
        return self._piece(sharp, True, False)

    def marks(self):
        """A piece without ink: glints, bubbles, painted signs."""
        return self._piece(180.0, False, True)

    def _piece(self, sharp, inside, plain):
        im = K.IM(f"{self.name}-{len(self.pieces)}")
        self.pieces.append((im, sharp, inside, plain))
        return im

    def metal(self, name, slot=None):
        lit, shadow, shine = METALS[name]
        return self.tones.tone(slot or name, lit, shadow, shine=shine)

    # -------------------------------------------------------------------------------- into Blender
    def _material(self, slot):
        found = bpy.data.materials.get(slot)
        if found:
            return found
        made = bpy.data.materials.new(slot)
        made.use_nodes = True
        principled = next(n for n in made.node_tree.nodes if n.bl_idname == "ShaderNodeBsdfPrincipled")
        principled.inputs["Base Color"].default_value = (*K.hexc(self.tones[slot]["lit"]), 1)
        principled.inputs["Roughness"].default_value = 1.0
        principled.inputs["Metallic"].default_value = 0.0
        made["hatch"] = 0
        made.use_backface_culling = slot.endswith(".far")
        return made

    def _object(self, im, sharp, inside):
        names = list(dict.fromkeys(im.m))
        mesh = bpy.data.meshes.new(im.name)
        mesh.from_pydata([tuple(p * self.scale) for p in im.v], [], im.f)
        for name in names:
            if name not in self.tones:
                raise ValueError(f"{self.name}: no tone for {name}")
            mesh.materials.append(self._material(name))
        mesh.polygons.foreach_set("material_index", [names.index(name) for name in im.m])
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
        bmesh.ops.dissolve_degenerate(bm, dist=1e-7, edges=bm.edges)
        if not getattr(im, "faced", False):
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if inside:
            bmesh.ops.reverse_faces(bm, faces=bm.faces)
        bm.to_mesh(mesh)
        bm.free()
        mesh.shade_smooth()
        if sharp < 180:
            mesh.set_sharp_from_angle(angle=math.radians(sharp))
        mesh.update()
        obj = bpy.data.objects.new(im.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj

    def objects(self):
        """The thing as at most two objects: what is inked, and the marks (ink 0)."""
        made = []
        for plain, name in ((False, "thing"), (True, "marks")):
            parts = [self._object(im, sharp, inside) for im, sharp, inside, p in self.pieces if p == plain and im.f]
            if not parts:
                continue
            bpy.ops.object.select_all(action="DESELECT")
            for part in parts:
                part.select_set(True)
            bpy.context.view_layer.objects.active = parts[0]
            if len(parts) > 1:
                bpy.ops.object.join()
            obj = bpy.context.view_layer.objects.active
            obj.name = obj.data.name = name
            if plain:
                obj["ink"] = 0
            made.append(obj)
        return made

    def write(self, path):
        """The thing as a .glb in a scene of its own; the number of its triangles."""
        K.reset()
        MM.reset()
        made = self.objects()
        os.makedirs(os.path.dirname(path), exist_ok=True)
        MM.export(path)
        return sum(len(f.vertices) - 2 for obj in made for f in obj.data.polygons)


# ------------------------------------------------------------------------------------------------- bodies a mark can lie on

class Revolved:
    """A body turned about the upright: its half width by height (a curve), its section round or of `sides` flat sides, or
    squared (a superellipse's `power`), `deep` its depth over its width."""

    def __init__(self, profile, sides=0, power=2.0, deep=1.0, turn=0.0, per=8):
        self.curve = smooth(profile, per)                # (half width, z), from the bottom up
        self.sides, self.power, self.deep, self.turn = sides, power, deep, turn
        self.bottom, self.top = self.curve[0][1], self.curve[-1][1]
        self.width = max(r for r, _ in self.curve)
        self.seg = sides or around(self.width)

    def half(self, z):
        """The half width at a height."""
        curve = self.curve
        if z <= curve[0][1]:
            return curve[0][0]
        for (r0, z0), (r1, z1) in zip(curve, curve[1:]):
            if z0 <= z <= z1 and z1 > z0:
                return lerp(r0, r1, (z - z0) / (z1 - z0))
        return curve[-1][0]

    def _section(self, a):
        """The section's point at an angle (0 to the right, -90 degrees the front), for a half width of 1."""
        if self.sides:
            step = 2 * math.pi / self.sides
            u = (a - self.turn) / step
            k = math.floor(u + 1e-9)
            p, q = self.turn + k * step, self.turn + (k + 1) * step
            t = u - k
            return lerp(math.cos(p), math.cos(q), t), lerp(math.sin(p), math.sin(q), t) * self.deep
        c, s = math.cos(a), math.sin(a)
        e = 2.0 / self.power
        return math.copysign(abs(c) ** e, c), math.copysign(abs(s) ** e, s) * self.deep

    def ring(self, r, z):
        start = self.turn if self.sides else 0.0
        return [Vector((x * r, y * r, z)) for x, y in (self._section(start + 2 * math.pi * k / self.seg) for k in range(self.seg))]

    def skin(self, im, mat, inset=0.0, grow=0.0):
        """The closed skin, `inset` inside it (or `grow` outside)."""
        curve = thinned(self.offset(inset - grow))
        rings = [im.add(self.ring(max(r, 1e-4), z)) for r, z in curve]
        for a, b in zip(rings, rings[1:]):
            im.bridge(a, b, mat)
        im.fan(rings[0], Vector((0, 0, curve[0][1])), mat, flip=True)
        im.fan(rings[-1], Vector((0, 0, curve[-1][1])), mat)

    def offset(self, inset):
        """The profile moved inward along its normals; what passes the middle is left out."""
        if abs(inset) < 1e-9:
            return self.curve
        out = []
        n = len(self.curve)
        for i, (r, z) in enumerate(self.curve):
            (r0, z0), (r1, z1) = self.curve[max(i - 1, 0)], self.curve[min(i + 1, n - 1)]
            dr, dz = r1 - r0, z1 - z0
            length = math.hypot(dr, dz) or 1.0
            nr, nz = dz / length, -dr / length
            out.append((r - nr * inset, z - nz * inset))
        lo, hi = self.bottom + inset, self.top - inset
        kept = [(max(r, 0.0), min(max(z, lo), hi)) for r, z in out if r > 0]
        # Heights only ever rise.
        rising = [kept[0]]
        for r, z in kept[1:]:
            if z > rising[-1][1] + 1e-6 or abs(r - rising[-1][0]) > 1e-6:
                rising.append((r, max(z, rising[-1][1])))
        return rising

    def front(self, x, z, lift=0.0):
        """The point of the near side at (x, z), `lift` out of it."""
        r = max(self.half(z), 1e-4)
        u = min(max(x / r, -0.999), 0.999)
        if self.sides:
            best = 0.0
            step = 2 * math.pi / self.sides
            for k in range(self.sides):
                (x0, y0), (x1, y1) = self._section(self.turn + k * step), self._section(self.turn + (k + 1) * step - 1e-7)
                if min(x0, x1) - 1e-9 <= u <= max(x0, x1) + 1e-9 and abs(x1 - x0) > 1e-9:
                    best = min(best, lerp(y0, y1, (u - x0) / (x1 - x0)))
            y = best
        else:
            y = -(1 - abs(u) ** self.power) ** (1 / self.power) * self.deep
        return Vector((x, y * r - lift, z))

    def polar(self, a, s):
        """The front's point at angle a (degrees, 0 right, 90 up) and share s of the way to the outline."""
        cz = (self.bottom + self.top) / 2
        d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a))))
        lo, hi = 0.0, 4.0
        for _ in range(40):
            mid = (lo + hi) / 2
            z = cz + d.y * mid
            inside = self.bottom <= z <= self.top and abs(d.x * mid) <= self.half(z)
            lo, hi = (mid, hi) if inside else (lo, mid)
        return d.x * lo * s, cz + d.y * lo * s


class Blown:
    """A body blown up from a front outline: `depth` its half depth in the middle, `flat` how flat its face is (2 a cushion,
    more a plate with a round rim). The outline must be seen whole from its centre."""

    def __init__(self, outline, centre=(0.0, 0.0), depth=0.5, flat=2.0, per=8, rings=7):
        self.outline = smooth(outline, per, closed=True)
        self.centre, self.depth, self.flat, self.rings = centre, depth, flat, rings
        self.bottom, self.top = min(z for _, z in self.outline), max(z for _, z in self.outline)
        self.width = max(abs(x) for x, _ in self.outline)
        self.polar_table = sorted((math.atan2(z - centre[1], x - centre[0]), math.hypot(x - centre[0], z - centre[1])) for x, z in self.outline)

    def reach(self, a):
        """How far the outline is from the centre at an angle (radians)."""
        a = math.atan2(math.sin(a), math.cos(a))
        table = self.polar_table
        for i in range(len(table)):
            a0, r0 = table[i - 1] if i else (table[-1][0] - 2 * math.pi, table[-1][1])
            a1, r1 = table[i]
            if a0 <= a <= a1:
                return lerp(r0, r1, (a - a0) / (a1 - a0)) if a1 > a0 else r1
        (a0, r0), (a1, r1) = table[-1], table[0]
        return lerp(r0, r1, (a - a0) / (a1 + 2 * math.pi - a0))

    def half(self, z):
        """The half width at a height (its right side)."""
        xs = []
        n = len(self.outline)
        for i in range(n):
            (x0, z0), (x1, z1) = self.outline[i], self.outline[(i + 1) % n]
            if (z0 - z) * (z1 - z) <= 0 and z0 != z1:
                xs.append(lerp(x0, x1, (z - z0) / (z1 - z0)))
        return max(xs) if xs else 0.0

    def moved(self, inset):
        """The outline moved inward, each point toward the centre by as much as it takes for its distance from the old one."""
        cx, cz = self.centre
        out, n = [], len(self.outline)
        for i, (x, z) in enumerate(self.outline):
            (x0, z0), (x1, z1) = self.outline[i - 1], self.outline[(i + 1) % n]
            tx, tz = x1 - x0, z1 - z0
            rx, rz = x - cx, z - cz
            r = math.hypot(rx, rz)
            across = abs(rx * tz - rz * tx) / (r * math.hypot(tx, tz) or 1.0)
            k = (r - inset / max(across, 0.5)) / r
            out.append((cx + rx * k, cz + rz * k))
        return out

    def within(self, outline, s):
        """The outline's likeness a share of the way out: its corners fade toward the middle, so that they leave no ridge."""
        cx, cz = self.centre
        even = min(self.reach(math.pi * k / 24) for k in range(48)) * 1.02
        out = []
        for x, z in outline:
            r = math.hypot(x - cx, z - cz)
            k = s * lerp(min(even / r, 1.0), 1.0, s ** 3)
            out.append((cx + (x - cx) * k, cz + (z - cz) * k))
        return out

    def _y(self, s, depth):
        return depth * (1 - min(s, 1.0) ** self.flat) ** 0.5

    def skin(self, im, mat, inset=0.0, grow=0.0):
        inset -= grow
        cx, cz = self.centre
        outline = self.moved(inset) if abs(inset) > 1e-9 else self.outline
        half = len(outline) // 2
        outline = thinned(outline[:half + 1])[:-1] + thinned(outline[half:] + outline[:1])[:-1]
        depth = self.depth - inset
        shares = [math.sin(math.pi / 2 * k / self.rings) for k in range(1, self.rings + 1)]
        for side in (-1, 1):
            rings = [im.add([Vector((x, side * self._y(s, depth), z)) for x, z in self.within(outline, s)]) for s in shares]
            im.fan(rings[0], Vector((cx, side * depth, cz)), mat, flip=side > 0)
            for a, b in zip(rings, rings[1:]):
                im.bridge(a, b, mat) if side < 0 else im.bridge(b, a, mat)

    def front(self, x, z, lift=0.0):
        cx, cz = self.centre
        d = math.hypot(x - cx, z - cz)
        s = 0.0
        if d > 1e-9:
            reach = self.reach(math.atan2(z - cz, x - cx))
            even = min(self.reach(math.pi * k / 24) for k in range(48)) * 1.02
            lo, hi = 0.0, 1.0
            for _ in range(24):
                mid = (lo + hi) / 2
                lo, hi = (mid, hi) if reach * mid * lerp(min(even / reach, 1.0), 1.0, mid ** 3) < d else (lo, mid)
            s = lo
        return Vector((x, -self._y(min(s, 0.999), self.depth) - lift, z))

    def polar(self, a, s):
        r = self.reach(math.radians(a)) * s
        return self.centre[0] + math.cos(math.radians(a)) * r, self.centre[1] + math.sin(math.radians(a)) * r


class Puffed:
    """A body all round about its centre, given by how far it reaches in a direction (a unit vector: x right, y back, z up)."""

    def __init__(self, reach, centre=(0.0, 0.0), rings=18, seg=72):
        self.reach3, self.centre, self.rings, self.seg = reach, centre, rings, seg
        table = [self._at(a, 90) for a in range(0, 360, 2)]
        self.outline = [(p.x, p.z) for p in table]
        self.bottom, self.top = min(z for _, z in self.outline), max(z for _, z in self.outline)
        self.width = max(abs(x) for x, _ in self.outline)
        self.tree = None

    def _at(self, a, off, inset=0.0):
        """The skin's point: `a` degrees round the front view, `off` degrees away from straight toward the viewer."""
        def point(a, off):
            a, off = math.radians(a), math.radians(off)
            d = Vector((math.cos(a) * math.sin(off), -math.cos(off), math.sin(a) * math.sin(off)))
            return d, d * self.reach3(d)
        d, p = point(a, off)
        if inset:
            e = 1.0
            u = point(a + e, off)[1] - point(a - e, off)[1]
            v = point(a, off + e)[1] - point(a, off - e)[1]
            n = u.cross(v)
            across = abs(n.normalized().dot(d)) if n.length > 1e-9 else 1.0
            p = d * (p.length - inset / max(across, 0.45))
        return p + Vector((self.centre[0], 0, self.centre[1]))

    def half(self, z):
        return Blown.half(self, z)

    def skin(self, im, mat, inset=0.0, grow=0.0):
        inset -= grow
        rings = [im.add([self._at(360 * k / self.seg, 180 * i / self.rings, inset) for k in range(self.seg)]) for i in range(1, self.rings)]
        im.fan(rings[0], self._at(0, 0.001, inset), mat, flip=True)
        for a, b in zip(rings, rings[1:]):
            im.bridge(a, b, mat)
        im.fan(rings[-1], self._at(0, 179.999, inset), mat)

    def front(self, x, z, lift=0.0):
        if self.tree is None:
            im = K.IM("front")
            self.skin(im, "front")
            self.tree = BVHTree.FromPolygons(im.v, [list(dict.fromkeys(f)) for f in im.f])
        cx, cz = self.centre
        for k in range(24):             # past the outline: the nearest point inside it
            share = 1 - k * 0.04
            hit = self.tree.ray_cast(Vector((cx + (x - cx) * share, -9, cz + (z - cz) * share)), Vector((0, 1, 0)))
            if hit[0] is not None:
                return Vector((x, hit[0].y - lift, z))
        return Vector((x, -lift, z))

    def polar(self, a, s):
        p = self._at(a, 90)
        return self.centre[0] + (p.x - self.centre[0]) * s, self.centre[1] + (p.z - self.centre[1]) * s


def hoop(im, points, radius, mat, seg=8, up=(0, 1, 0)):
    """A closed rod along points that come round again."""
    pts = [Vector(p) for p in points]
    n = len(pts)
    rings = []
    for i, p in enumerate(pts):
        t = (pts[(i + 1) % n] - pts[i - 1]).normalized()
        a = (Vector(up) - Vector(up).dot(t) * t).normalized()
        b = t.cross(a)
        rings.append(im.add([p + (a * math.cos(2 * math.pi * k / seg) + b * math.sin(2 * math.pi * k / seg)) * radius for k in range(seg)]))
    for i in range(n):
        im.bridge(rings[i], rings[(i + 1) % n], mat)


def bead(im, centre, radius, mat):
    """A small ball."""
    n = around(radius, EVEN * 1.5)
    rows = max(4, n // 2)
    profile = [(radius * math.sin(math.pi * i / rows), -radius * math.cos(math.pi * i / rows)) for i in range(1, rows)]
    K.lathe(im, [(0.0, -radius)] + profile + [(0.0, radius)], seg=n, mat=mat, axis_matrix=K.MOVE(*centre))


def filled(im, body, inset, level, mat, top, wave=0.0):
    """What a body holds: its skin `inset` inside, up to a height, with a surface of its own on top."""
    whole = K.IM("fill")
    body.skin(whole, mat, inset=inset)
    bm = bmesh.new()
    verts = [bm.verts.new(p) for p in whole.v]
    for face in whole.f:
        ids = list(dict.fromkeys(face))
        if len(ids) > 2:
            try:
                bm.faces.new([verts[i] for i in ids])
            except ValueError:
                pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    geom = list(bm.verts) + list(bm.edges) + list(bm.faces)
    cut = bmesh.ops.bisect_plane(bm, geom=geom, plane_co=(0, 0, level), plane_no=(wave, 0, 1), clear_outer=True)
    rim = [e for e in cut["geom_cut"] if isinstance(e, bmesh.types.BMEdge)]
    before = set(bm.faces)
    bmesh.ops.contextual_create(bm, geom=rim)
    lid = set(bm.faces) - before
    bm.verts.index_update()
    start = im.add([v.co.copy() for v in bm.verts])[0]
    for face in bm.faces:
        im.face([start + v.index for v in face.verts], top if face in lid else mat)
    bm.free()


# ------------------------------------------------------------------------------------------------- marks

def sheet(loops, fine):
    """A flat shape (its outline, then its holes) cut into triangles no longer than `fine`: points and faces."""
    loops = [[Vector((x, z, 0)) for x, z in loop] for loop in loops]
    flat = [p for loop in loops for p in loop]
    bm = bmesh.new()
    verts = [bm.verts.new(p) for p in flat]
    for tri in tessellate_polygon(loops):
        if len(set(tri)) == 3:
            try:
                bm.faces.new([verts[i] for i in tri])
            except ValueError:
                pass
    for _ in range(6):
        long = [e for e in bm.edges if e.calc_length() > fine]
        if not long:
            break
        bmesh.ops.subdivide_edges(bm, edges=long, cuts=1, use_grid_fill=False)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    bm.verts.index_update()
    out = [(v.co.x, v.co.y) for v in bm.verts], [[v.index for v in f.verts] for f in bm.faces]
    bm.free()
    return out


def lay(im, body, loops, mat, lift=0.0008, fine=0.16):
    """A flat shape laid on a body's front."""
    points, faces = sheet(loops, fine)
    start = im.add([body.front(x, z, lift) for x, z in points])[0]
    for face in faces:
        a, b, c = (im.v[start + i] for i in face)
        ids = [start + i for i in face]
        # Its face toward the viewer.
        im.face(ids if (b - a).cross(c - a).y < 0 else ids[::-1], mat)
    im.faced = True


def plate(im, body, loops, mat, lift=0.012, side=None, fine=0.22, sink=0.02):
    """A flat shape laid on a body's front as a thin plate with a rim."""
    lay(im, body, loops, mat, lift, fine)
    im.faced = False
    for loop in loops:
        n = len(loop)
        near = im.add([body.front(x, z, lift) for x, z in loop])
        far = im.add([body.front(x, z, -sink) for x, z in loop])
        for i in range(n):
            j = (i + 1) % n
            im.face((near[i], near[j], far[j], far[i]), side or mat)


def disc(x, z, r, seg=24, squash=1.0, turn=0.0):
    c, s = math.cos(turn), math.sin(turn)
    points = [(r * math.cos(2 * math.pi * k / seg), r * squash * math.sin(2 * math.pi * k / seg)) for k in range(seg)]
    return [(x + px * c - pz * s, z + px * s + pz * c) for px, pz in points]


def star(x, z, r, inner=0.28, points=4, turn=math.pi / 2):
    out = []
    for k in range(points * 2):
        a = turn + math.pi * k / points
        d = r if k % 2 == 0 else r * inner
        out.append((x + d * math.cos(a), z + d * math.sin(a)))
    return out


def stroke(points, widths):
    """A brush stroke's outline along points, thin at its ends."""
    line = K.curve_points(points, 17)
    n = len(line)
    if not isinstance(widths, (list, tuple)):
        widths = [widths * math.sin(math.pi * min(max(i / (n - 1), 0.04), 0.96)) ** 0.6 for i in range(n)]
    return K.ribbon_outline(line, widths)


def glint(im, body, mat, a0, a1, s=0.8, width=0.05, lift=0.004):
    """A glint on the glass, along the outline from one angle to another (degrees)."""
    points = [body.polar(lerp(a0, a1, k / 8), s) for k in range(9)]
    lay(im, body, [stroke(points, width)], mat, lift, fine=0.12)
