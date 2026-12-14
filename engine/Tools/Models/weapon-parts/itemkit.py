# Helpers for GM3's item samples (scratch, the manager's): a mesh builder for hard items, lofts, lathes, slabs cut from
# an outline, gems, the study's cel materials with a glow record, the render and its ink.
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.geometry import tessellate_polygon

FIT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "anime"))   # kit2: the anime family's kit
sys.path.insert(0, FIT)
from kit2 import Curve1, hexc, smoothstep, toon  # noqa: E402,F401

INK = "#43282a"
MATERIALS = {}     # name -> material
GLOW = {}          # material name -> (colour, strength)
TONES = {}         # material name -> (lit, shadow)
MAKE = None        # a replacement maker of materials (name, lit, shadow) -> material: the game's kind, for an export


def material(name, lit, shadow, band=0.30, shine=None, glow=None, inside=None):
    """A cel material by name (made once): lit and shadow tones, a hard highlight (colour, roughness, threshold), a glow
    (colour, strength) for the glow pass."""
    if name not in MATERIALS:
        MATERIALS[name] = MAKE(name, lit, shadow) if MAKE else toon(name, lit, shadow, band=band, shine=shine, inside=inside)
        TONES[name] = (lit, shadow)
        if glow:
            GLOW[name] = glow
    return MATERIALS[name]


class IM:
    """An item's mesh being made: points, faces, each face's material name."""

    def __init__(self, name):
        self.name = name
        self.v = []
        self.f = []
        self.m = []

    def add(self, pts):
        start = len(self.v)
        self.v.extend(Vector(p) for p in pts)
        return list(range(start, start + len(pts)))

    def face(self, indices, mat):
        self.f.append(tuple(indices))
        self.m.append(mat)

    def bridge(self, r0, r1, mat="main", closed=True, mats=None):
        n = len(r0)
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            self.f.append((r0[i], r0[j], r1[j], r1[i]))
            self.m.append(mats[i] if mats else mat)

    def fan(self, ring, point, mat="main", flip=False):
        c = self.add([point])[0]
        n = len(ring)
        for i in range(n):
            j = (i + 1) % n
            self.f.append((ring[j], ring[i], c) if flip else (ring[i], ring[j], c))
            self.m.append(mat)

    def cap(self, ring, mat="main"):
        """A flat cap over a ring of any outline (cut into triangles)."""
        pts = [self.v[i] for i in ring]
        for a, b, c in tessellate_polygon([pts]):
            self.f.append((ring[a], ring[b], ring[c]))
            self.m.append(mat)

    def merge(self, other, matrix=None):
        base = len(self.v)
        self.v.extend((matrix @ p) if matrix else p.copy() for p in other.v)
        self.f.extend(tuple(i + base for i in face) for face in other.f)
        self.m.extend(other.m)
        return self

    def moved(self, matrix):
        self.v = [matrix @ p for p in self.v]
        return self

    def mirrored(self, axis=0):
        out = IM(self.name + "-mirror")
        out.v = [Vector((-p.x, p.y, p.z)) if axis == 0 else Vector((p.x, -p.y, p.z)) if axis == 1 else Vector((p.x, p.y, -p.z))
                 for p in self.v]
        out.f = [tuple(reversed(face)) for face in self.f]
        out.m = list(self.m)
        return out

    def build(self, sharp=30.0, matrix=None, collection=None):
        """The object: normals turned outward, smooth below the sharp angle (degrees), hard above."""
        names = []
        for name in self.m:
            if name not in names:
                names.append(name)
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata([tuple(p) for p in self.v], [], self.f)
        mesh.update()
        for name in names:
            mesh.materials.append(MATERIALS[name])
        mesh.polygons.foreach_set("material_index", [names.index(name) for name in self.m])
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(mesh)
        bm.free()
        mesh.shade_smooth()
        mesh.set_sharp_from_angle(angle=math.radians(sharp))
        mesh.update()
        obj = bpy.data.objects.new(self.name, mesh)
        (collection or bpy.context.scene.collection).objects.link(obj)
        if matrix:
            obj.matrix_world = matrix
        return obj


def loft(im, rings, mats=None, mat="main", cap_start=None, cap_end=None, closed=True):
    """Bridges rings of points (each a list of Vectors, the same count). mats: a material per segment around."""
    made = [im.add(ring) for ring in rings]
    for r0, r1 in zip(made, made[1:]):
        im.bridge(r0, r1, mat, closed, mats)
    if cap_start:
        im.cap(list(reversed(made[0])), cap_start)
    if cap_end:
        im.cap(made[-1], cap_end)
    return made


def lathe(im, profile, seg=32, mat="main", axis_matrix=None, mats=None):
    """A profile [(radius, height)] turned about Z (then laid by the matrix). A radius of 0 at an end closes it.
    mats: a material per profile segment."""
    rings = []
    for r, z in profile:
        if r <= 1e-9:
            rings.append(Vector((0, 0, z)))
        else:
            rings.append([Vector((r * math.cos(2 * math.pi * k / seg), r * math.sin(2 * math.pi * k / seg), z)) for k in range(seg)])
    if axis_matrix:
        rings = [axis_matrix @ r if isinstance(r, Vector) else [axis_matrix @ p for p in r] for r in rings]
    made = [None if isinstance(r, Vector) else im.add(r) for r in rings]
    for i in range(len(rings) - 1):
        name = mats[i] if mats else mat
        a, b = made[i], made[i + 1]
        if a is not None and b is not None:
            im.bridge(a, b, name)
        elif a is None and b is not None:
            im.fan(b, rings[i], name, flip=True)
        elif a is not None and b is None:
            im.fan(a, rings[i + 1], name)
    return made


def inset(outline, amount):
    """A closed outline [(x, z)] moved inward by the amount along its corners' bisectors (counter-clockwise outlines)."""
    n = len(outline)
    out = []
    for i in range(n):
        p0, p1, p2 = Vector(outline[i - 1]), Vector(outline[i]), Vector(outline[(i + 1) % n])
        d0, d1 = (p1 - p0), (p2 - p1)
        if d0.length < 1e-9 or d1.length < 1e-9:
            out.append(tuple(p1))
            continue
        d0.normalize()
        d1.normalize()
        n0, n1 = Vector((-d0.y, d0.x)), Vector((-d1.y, d1.x))       # inward normals of a counter-clockwise outline
        bis = n0 + n1
        if bis.length < 1e-6:
            bis = n0
        bis.normalize()
        scale = 1.0 / max(bis.dot(n0), 0.35)
        out.append(tuple(p1 + bis * amount * scale))
    return out


def rounded(outline, radius, steps=3):
    """The outline with every corner cut by a small arc (so two bevels never meet at a hard corner)."""
    n = len(outline)
    out = []
    for i in range(n):
        p0, p1, p2 = Vector(outline[i - 1]), Vector(outline[i]), Vector(outline[(i + 1) % n])
        a, b = p0 - p1, p2 - p1
        r = min(radius, a.length * 0.45, b.length * 0.45)
        if r < 1e-6 or abs(a.normalized().dot(b.normalized())) > 0.995:
            out.append(tuple(p1))
            continue
        start, end = p1 + a.normalized() * r, p1 + b.normalized() * r
        for k in range(steps + 1):
            u = k / steps
            q = (1 - u) ** 2 * start + 2 * u * (1 - u) * p1 + u ** 2 * end
            out.append(tuple(q))
    return out


def area(outline):
    return 0.5 * sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(outline, outline[1:] + outline[:1]))


def slab(im, outline, depth, bevel, mat="main", side=None, face=None, y=0.0, crown=0.0):
    """A plate cut from an outline [(x, z)] in the XZ plane, `depth` thick about y, its rim bevelled. `side` and `face`
    name other materials for the rim and the two faces; `crown` bulges the faces' inner outline outward (a cushion)."""
    if area(outline) < 0:
        outline = list(reversed(outline))
    inner = inset(outline, bevel)
    y0, y1 = y - depth / 2, y + depth / 2
    front = im.add([Vector((x, y0 - crown, z)) for x, z in inner])
    front_rim = im.add([Vector((x, y0 + bevel, z)) for x, z in outline])
    back_rim = im.add([Vector((x, y1 - bevel, z)) for x, z in outline])
    back = im.add([Vector((x, y1 + crown, z)) for x, z in inner])
    im.cap(front, face or mat)
    im.bridge(front, front_rim, side or mat)
    im.bridge(front_rim, back_rim, side or mat)
    im.bridge(back_rim, back, side or mat)
    im.cap(list(reversed(back)), face or mat)
    return im


def curve_points(anchors, count):
    """count points on a smooth curve through 2D or 3D anchors."""
    lengths = [0.0]
    for a, b in zip(anchors, anchors[1:]):
        lengths.append(lengths[-1] + max((Vector(b) - Vector(a)).length, 1e-9))
    curve = Curve1([(t, tuple(p)) for t, p in zip(lengths, anchors)])
    total = lengths[-1]
    return [tuple(curve(total * i / (count - 1))) for i in range(count)]


def ribbon_outline(spine, widths):
    """A closed outline about a 2D spine [(x, z)]: half widths along it (a tapering arm, a leaf, a horn)."""
    left, right = [], []
    n = len(spine)
    for i in range(n):
        a = Vector(spine[max(i - 1, 0)])
        b = Vector(spine[min(i + 1, n - 1)])
        t = (b - a).normalized()
        normal = Vector((-t.y, t.x))
        p = Vector(spine[i])
        w = widths[i] if isinstance(widths, (list, tuple)) else widths
        left.append(tuple(p + normal * w))
        right.append(tuple(p - normal * w))
    return left + list(reversed(right))


def tube(im, points, radius, seg=12, mat="main", reference=(0, 1, 0), flat=1.0, caps=True):
    """A round (or flattened) rod along 3D points; radius a number or one per point."""
    pts = [Vector(p) for p in points]
    n = len(pts)
    rings = []
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized()
        ref = Vector(reference)
        a = ref - ref.dot(t) * t
        if a.length < 1e-6:
            a = Vector((1, 0, 0)) - Vector((1, 0, 0)).dot(t) * t
        a.normalize()
        b = t.cross(a)
        r = radius[i] if isinstance(radius, (list, tuple)) else radius
        rings.append(im.add([p + (a * math.cos(2 * math.pi * k / seg) * flat + b * math.sin(2 * math.pi * k / seg)) * r
                             for k in range(seg)]))
    for r0, r1 in zip(rings, rings[1:]):
        im.bridge(r0, r1, mat)
    if caps:
        im.fan(rings[0], pts[0], mat, flip=True)
        im.fan(rings[-1], pts[-1], mat)
    return rings


def gem(im, centre, radius, facets=8, mat="gem", height=0.55, table=0.55, axis_matrix=None, back=True, turn=0.0):
    """A cut stone: a flat table, a facetted crown down to the girdle, a point behind. Its axis is Z (then the matrix)."""
    c = Vector(centre)
    m = axis_matrix or Matrix.Identity(4)

    def ring(r, z, shift=0.0):
        return [c + (m.to_3x3() @ Vector((r * math.cos(2 * math.pi * (k + shift) / facets + turn),
                                          r * math.sin(2 * math.pi * (k + shift) / facets + turn), z))) for k in range(facets)]
    top = im.add(ring(radius * table, radius * height))
    girdle = im.add(ring(radius, 0.0))
    im.cap(top, mat)
    im.bridge(girdle, top, mat)
    if back:
        im.fan(list(reversed(girdle)), c + (m.to_3x3() @ Vector((0, 0, -radius * height * 1.2))), mat)
    return im


def ROT(axis, degrees):
    return Matrix.Rotation(math.radians(degrees), 4, axis)


def MOVE(x, y, z):
    return Matrix.Translation(Vector((x, y, z)))


# ---------------------------------------------------------------------------------------------- the render

def reset():
    for collection in (bpy.data.objects, bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights,
                       bpy.data.linestyles):
        for block in list(collection):
            collection.remove(block)
    MATERIALS.clear()
    GLOW.clear()
    TONES.clear()


def setup_render(scene, width, height, samples=64):
    render = scene.render
    engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in engines else "BLENDER_EEVEE_NEXT"
    render.resolution_x = round(width)
    render.resolution_y = round(height)
    render.resolution_percentage = 100
    render.film_transparent = True
    render.filter_size = 1.2
    render.use_compositing = False
    render.use_sequencer = False
    render.image_settings.file_format = "PNG"
    render.image_settings.color_mode = "RGBA"
    render.image_settings.color_depth = "8"
    scene.eevee.taa_render_samples = samples
    scene.eevee.shadow_ray_count = 2
    scene.eevee.shadow_step_count = 8
    scene.eevee.use_raytracing = False
    scene.eevee.use_fast_gi = False
    scene.display_settings.display_device = "sRGB"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    world = scene.world or bpy.data.worlds.new("World")
    scene.world = world
    nodes = world.node_tree.nodes
    nodes.clear()
    background = nodes.new("ShaderNodeBackground")
    background.inputs["Color"].default_value = (0, 0, 0, 1)
    output = nodes.new("ShaderNodeOutputWorld")
    world.node_tree.links.new(background.outputs[0], output.inputs["Surface"])


def setup_ink(scene, outline=2.3, inner=1.25, ink=INK, crease=True, boundary=True, on=True):
    render = scene.render
    render.use_freestyle = on
    if not on:
        return
    render.line_thickness_mode = "ABSOLUTE"
    settings = bpy.context.view_layer.freestyle_settings
    settings.crease_angle = math.radians(120)
    settings.use_smoothness = False
    settings.use_culling = False
    for lineset in list(settings.linesets):
        settings.linesets.remove(lineset)
    for name, width, is_outline in (("Outline", outline, True), ("Inner", inner, False)):
        lineset = settings.linesets.new(name)
        lineset.linestyle = bpy.data.linestyles.new(name)
        lineset.linestyle.color = hexc(ink)
        lineset.linestyle.thickness = width
        lineset.linestyle.caps = "ROUND"
        lineset.select_by_visibility = True
        lineset.visibility = "VISIBLE"
        lineset.select_by_edge_types = True
        lineset.select_silhouette = not is_outline
        lineset.select_border = not is_outline
        lineset.select_crease = (not is_outline) and crease
        lineset.select_material_boundary = (not is_outline) and boundary
        lineset.select_contour = is_outline
        lineset.select_external_contour = False


def camera_ortho(scene, centre, width_m, yaw=0.0, pitch=0.0, distance=10.0):
    """An orthographic camera looking at the centre from the front (-Y), turned by yaw about Z and lifted by pitch."""
    for obj in [o for o in scene.objects if o.type == "CAMERA"]:
        bpy.data.objects.remove(obj)
    data = bpy.data.cameras.new("camera")
    data.type = "ORTHO"
    data.ortho_scale = width_m
    data.clip_start = 0.1
    data.clip_end = 100
    data.sensor_fit = "HORIZONTAL"
    camera = bpy.data.objects.new("camera", data)
    scene.collection.objects.link(camera)
    aim = Vector(centre)
    back = Matrix.Rotation(math.radians(yaw), 3, "Z") @ (Matrix.Rotation(math.radians(pitch), 3, "X") @ Vector((0, -distance, 0)))
    camera.location = aim + back
    camera.rotation_euler = (aim - camera.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = camera
    return camera


def sun(scene, toward=(-0.45, -0.85, 0.30)):
    for obj in [o for o in scene.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(obj)
    light = bpy.data.lights.new("sun", "SUN")
    light.energy = math.pi
    light.angle = math.radians(0.8)
    light.use_shadow = True
    light.shadow_maximum_resolution = 0.00025
    light.use_shadow_jitter = True
    light.shadow_jitter_overblur = 0.5
    obj = bpy.data.objects.new("sun", light)
    scene.collection.objects.link(obj)
    obj.rotation_euler = Vector(toward).normalized().to_track_quat("Z", "Y").to_euler()
    return obj


def render(scene, path):
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("wrote", path)


def render_glow(scene, path):
    """The glow pass: every material black but the glowing ones, in their glow colour; no ink. Laid over by compose."""
    saved = {}
    for name, mat in MATERIALS.items():
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        output = next(n for n in nodes if n.type == "OUTPUT_MATERIAL")
        saved[name] = output.inputs["Surface"].links[0].from_socket
        emission = nodes.new("ShaderNodeEmission")
        emission.name = "glow-pass"
        colour, strength = GLOW.get(name, ("#000000", 0.0))
        emission.inputs[0].default_value = (*hexc(colour), 1)
        emission.inputs[1].default_value = strength
        links.new(emission.outputs[0], output.inputs["Surface"])
    freestyle = scene.render.use_freestyle
    scene.render.use_freestyle = False
    render(scene, path)
    scene.render.use_freestyle = freestyle
    for name, mat in MATERIALS.items():
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        output = next(n for n in nodes if n.type == "OUTPUT_MATERIAL")
        links.new(saved[name], output.inputs["Surface"])
        nodes.remove(nodes["glow-pass"])


# ---------------------------------------------------------------------------------------------- small parts

def bead(im, centre, radius, mat, seg=12):
    rows = 6
    profile = [(radius * math.sin(math.pi * i / rows), -radius * math.cos(math.pi * i / rows)) for i in range(rows + 1)]
    profile[0], profile[-1] = (0.0, -radius), (0.0, radius)
    lathe(im, profile, seg=seg, mat=mat, axis_matrix=MOVE(*centre))


def torus(im, radius, tube_radius, mat, seg=48, around=10, flat=1.0, matrix=None):
    """A ring about Z (then the matrix): `tube_radius` its thickness, `flat` squeezes it along Z."""
    profile = [(radius + tube_radius * math.cos(2 * math.pi * k / around), tube_radius * flat * math.sin(2 * math.pi * k / around))
               for k in range(around + 1)]
    lathe(im, profile, seg=seg, mat=mat, axis_matrix=matrix)


def face_gems(im, x, z, depth, radius, mat, facets=8, both=True, height=0.55, table=0.55):
    """A cut stone on the front (and the back) of a part `depth` thick at (x, z)."""
    for face in ((-1, 1) if both else (-1,)):
        gem(im, (x, face * depth, z), radius, facets=facets, mat=mat, axis_matrix=ROT("X", -90 * face), back=False,
            turn=math.pi / facets, height=height, table=table)
